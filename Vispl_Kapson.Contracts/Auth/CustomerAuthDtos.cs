using System.ComponentModel.DataAnnotations;

namespace Vispl_Kapson.Contracts.Auth;

public sealed class RegisterCustomerRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(20, MinimumLength = 8)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    public string? PreferredStoreCode { get; set; }
    public bool MarketingConsent { get; set; }
}

public sealed class UpdatePreferredStoreRequest
{
    [Required, StringLength(30, MinimumLength = 2)]
    public string PreferredStoreCode { get; set; } = string.Empty;
}

public sealed class CustomerLoginRequest
{
    [Required]
    public string Identifier { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public string? DeviceId { get; set; }
}

public sealed record CustomerProfileDto(
    string Id,
    string FullName,
    string Email,
    string PhoneNumber,
    string? PreferredStoreCode,
    string LoyaltyTier,
    int LoyaltyPoints,
    bool IsActive,
    DateTimeOffset CreatedUtc,
    DateTimeOffset? LastLoginUtc);

public sealed record CustomerTokenGrant(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    string TokenType,
    CustomerProfileDto Profile);

