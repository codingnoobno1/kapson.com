<#
.SYNOPSIS
    Deploys the Kapson Unified Retail Platform (Bicep IaC + .NET 9 Host Zip Deploy) to Azure.
.EXAMPLE
    .\deploy-azure.ps1 -ResourceGroup rg-kapson-platform-dev -Location centralindia
#>
[CmdletBinding()]
param(
    [string]$SubscriptionId = '69c3129e-7042-4dd1-9603-a2a8070380f9',
    [string]$ResourceGroup  = 'rg-kapson-platform-dev',
    [string]$Location       = 'centralindia',
    [string]$SqlLocation    = '',
    [string]$ParameterFile  = 'parameters.dev.json',
    [string]$WebAppName     = '',
    [switch]$SkipInfra,
    [switch]$SkipApp
)

$ErrorActionPreference = 'Stop'
$az = 'C:\Program Files (x86)\Microsoft SDKs\Azure\CLI2\wbin\az.cmd'
if (-not (Test-Path $az)) { $az = 'az' }

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $SqlLocation) { $SqlLocation = $Location }

function New-RandomBase64Key([int]$bytes = 48) {
    $buf = New-Object byte[] $bytes
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($buf)
    [Convert]::ToBase64String($buf)
}

Write-Host "==> Selecting subscription $SubscriptionId" -ForegroundColor Cyan
& $az account set --subscription $SubscriptionId
if ($LASTEXITCODE -ne 0) { throw "az account set failed" }

Write-Host "==> Ensuring resource group $ResourceGroup ($Location)" -ForegroundColor Cyan
& $az group create --name $ResourceGroup --location $Location --output none
if ($LASTEXITCODE -ne 0) { throw "az group create failed" }

$targetWebAppName = $WebAppName
if (-not $SkipInfra) {
    $sqlPassword       = if ($env:KAPSON_SQL_PASSWORD)        { $env:KAPSON_SQL_PASSWORD }        else { "Kps!Sql#" + [Guid]::NewGuid().ToString("N").Substring(0, 12) }
    $bootstrapPassword = if ($env:KAPSON_BOOTSTRAP_PASSWORD)  { $env:KAPSON_BOOTSTRAP_PASSWORD }  else { "Admin@1234" }
    $enterpriseKey     = if ($env:KAPSON_ENTERPRISE_KEY)      { $env:KAPSON_ENTERPRISE_KEY }      else { New-RandomBase64Key 48 }
    $customerKey       = if ($env:KAPSON_CUSTOMER_KEY)        { $env:KAPSON_CUSTOMER_KEY }        else { New-RandomBase64Key 48 }

    $runtimeParamsPath = Join-Path ([IO.Path]::GetTempPath()) ("kapson-params-" + [Guid]::NewGuid().ToString("N") + ".json")
    try {
        @{
            '$schema'        = 'https://schema.management.azure.com/schemas/2019-04-01/deploymentParameters.json#'
            contentVersion   = '1.0.0.0'
            parameters       = @{
                location               = @{ value = $Location }
                sqlLocation            = @{ value = $SqlLocation }
                sqlAdminPassword       = @{ value = $sqlPassword }
                enterpriseSigningKey   = @{ value = $enterpriseKey }
                customerSigningKey     = @{ value = $customerKey }
                bootstrapAdminPassword = @{ value = $bootstrapPassword }
            }
        } | ConvertTo-Json -Depth 5 | Set-Content -Path $runtimeParamsPath -Encoding UTF8

        Write-Host "==> Validating & deploying main.bicep (Core + 4-DB SQL + Scale-Out Prep)" -ForegroundColor Cyan
        $deployOut = & $az deployment group create `
            --resource-group $ResourceGroup `
            --name "kapson-platform-$(Get-Date -Format 'yyyyMMdd-HHmmss')" `
            --template-file (Join-Path $PSScriptRoot 'main.bicep') `
            --parameters "@$(Join-Path $PSScriptRoot $ParameterFile)" `
            --parameters "@$runtimeParamsPath" `
            --output json
        if ($LASTEXITCODE -ne 0) { throw "Bicep deployment failed" }
    } finally {
        if (Test-Path $runtimeParamsPath) { Remove-Item $runtimeParamsPath -Force -ErrorAction SilentlyContinue }
    }

    $parsed = $deployOut | ConvertFrom-Json
    $targetWebAppName = $parsed.properties.outputs.webAppName.value
    $webAppUrl  = $parsed.properties.outputs.webAppUrl.value
    $sqlFqdn    = $parsed.properties.outputs.sqlServerFqdn.value
    Write-Host "   Web App:    $webAppUrl" -ForegroundColor Green
    Write-Host "   SQL Server: $sqlFqdn (4 separated DBs)" -ForegroundColor Green
} else {
    if ([string]::IsNullOrWhiteSpace($targetWebAppName)) {
        $targetWebAppName = & $az webapp list -g $ResourceGroup --query "[?!contains(name, '-hrms-')][0].name" -o tsv
    }
}

if (-not $SkipApp) {
    $buildDir   = Join-Path $repoRoot '.build\azure-publish'
    $zipPath    = Join-Path $repoRoot '.build\kapson-platform.zip'
    if (Test-Path $buildDir) { Remove-Item $buildDir -Recurse -Force }
    if (Test-Path $zipPath)  { Remove-Item $zipPath -Force }
    New-Item -ItemType Directory -Force (Split-Path -Parent $zipPath) | Out-Null

    Write-Host "==> Publishing Vispl_Kapson.Host (Release, linux-x64 framework-dependent)" -ForegroundColor Cyan
    & dotnet publish (Join-Path $repoRoot 'Vispl_Kapson.Host\Vispl_Kapson.Host.csproj') -c Release -r linux-x64 --self-contained false -o $buildDir --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

    # Create POSIX forward-slash ZIP (PowerShell Compress-Archive writes '\' which Linux Kudu rejects)
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zipStream = [IO.File]::Open($zipPath, [IO.FileMode]::Create)
    try {
        $archive = New-Object System.IO.Compression.ZipArchive($zipStream, [System.IO.Compression.ZipArchiveMode]::Create, $false)
        try {
            $rootPrefix = (Resolve-Path $buildDir).Path.TrimEnd('\') + '\'
            Get-ChildItem -Path $buildDir -Recurse -File | ForEach-Object {
                $relPath = $_.FullName.Substring($rootPrefix.Length).Replace('\', '/')
                [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $relPath, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
            }
        } finally { $archive.Dispose() }
    } finally { $zipStream.Dispose() }

    Write-Host "==> Deploying package to Azure App Service ($targetWebAppName)" -ForegroundColor Cyan
    & $az webapp deploy --resource-group $ResourceGroup --name $targetWebAppName --src-path $zipPath --type zip --clean true --restart true
    if ($LASTEXITCODE -ne 0) { throw "az webapp deploy failed" }
}

Write-Host "==> Azure deployment complete!" -ForegroundColor Green
