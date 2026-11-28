namespace Vispl_Kapson.Contracts.Auth;

/// <summary>
/// Enterprise identity portals — evolved from Vispl.HRManagement AccountPortal
/// to cover 100% of Kapsons Retail ERP Scope Document (17 Phase 1/2 modules +
/// 12 additional functional areas + VISPL FinSys + kapson_hrms).
/// Customer shoppers live in a physically separate CustomerAuthDb and never appear in this enum.
/// </summary>
public enum AccountPortal
{
    Platform = 0,
    Hr = 1,
    Employee = 2,
    Candidate = 3,
    Erp = 4,
    Operations = 5,
    Pos = 6,
    Vendor = 7,
    AssetAdmin = 8,
    Director = 9,
    Finance = 10,
    SupplyChain = 11,
    VisualMerchandising = 12,
    Projects = 13,
    Marketing = 14,
    SecurityIt = 15,
    ComplianceQuality = 16
}

public sealed record PortalDescriptor(
    AccountPortal Portal,
    string Code,
    string Title,
    string Subtitle,
    string DefaultPath,
    string Badge,
    string ChannelPolicyKey,
    string Group);

public static class PortalRegistry
{
    public static readonly IReadOnlyList<PortalDescriptor> All =
    [
        // ── Control Plane & Director Executive ───────────────────────────────
        new(AccountPortal.Platform, "ADMIN", "Platform Admin", "Clients, dynamic brands CMS, nearby stores, RBAC, Mobile API gates and 4-DB infra.", "admin/dashboard", "CONTROL PLANE", "Platform", "Control & Executive"),
        new(AccountPortal.Director, "DIRECTOR", "Director & Digital Analytics", "Executive KPIs, kapson.com analytics, KAPSONS NOW 30-min dark stores and AI approvals.", "director", "DIRECTOR · DIGITAL", "DirectorPortal", "Control & Executive"),

        // ── Core Retail ERP, Finance & Supply Chain ──────────────────────────
        new(AccountPortal.Erp, "ERP", "Merchandise, Procurement & Inventory", "Garment Item Master, Brand PO/SO, GRN 3-way match, FIFO lots, colour/size mapping & replenishment.", "erp", "PHASE 1 · CORE ERP", "ErpPortal", "Core ERP, Finance & Supply Chain"),
        new(AccountPortal.Finance, "FIN", "Accounts, Finance & Budgets (FinSys)", "VISPL FinSys Chart of Accounts, multi-currency vouchers, automatic TCS on brand bills, GRNI & budgets.", "finance", "PHASE 1 · FINSYS", "FinancePortal", "Core ERP, Finance & Supply Chain"),
        new(AccountPortal.SupplyChain, "SCM", "Supply Chain, WMS & Own Production", "Warehouse/store groups, inbound gate passes, 45-day IST screener, Auto-PO & own-brand EAN production.", "scm", "SCM · PHASE 1+2", "SupplyChainPortal", "Core ERP, Finance & Supply Chain"),

        // ── Store Operations, VM Studio & Projects Lifecycle ─────────────────
        new(AccountPortal.Operations, "OPS", "Store Operations & Mobile KPIs", "Daily/weekly/yearly store targets, push/pull & AI flaw alerts, and KAPSONS auto-replenishment control.", "ops", "OPERATIONS", "OperationsPortal", "Store Operations, VM & Lifecycle"),
        new(AccountPortal.VisualMerchandising, "VM", "Visual Merchandising & PSPD Studio", "Automated PSPD per sq ft/day, store floor layouts, mannequin outfit approvals & AI window checks.", "vm", "VM · STUDIO · PSPD", "VmPortal", "Store Operations, VM & Lifecycle"),
        new(AccountPortal.Projects, "PROJECTS", "BD & New-Store Projects", "BD scientific location studies → Projects opening checkpoints → 12-week AI handover to Operations.", "projects", "BD → PROJECTS", "ProjectsPortal", "Store Operations, VM & Lifecycle"),

        // ── Store Counter, CRM/Marketing & Brand Partners ────────────────────
        new(AccountPortal.Pos, "POS", "Store & Touch POS", "Counter & mobile billing, FIFO selling, dual-MRP pop-up, return/exchange verification & shifts.", "pos", "STORE COUNTER", "PosPortal", "Commerce, POS & Brand Partners"),
        new(AccountPortal.Marketing, "MARKETING", "CRM Loyalty & Campaigns", "Loyalty wallets, festival schemes and Core (low cap) vs. Fashion (higher cap) discount rules.", "marketing", "CRM · CAMPAIGNS", "MarketingPortal", "Commerce, POS & Brand Partners"),
        new(AccountPortal.Vendor, "VENDOR", "Vendor / B2B Brand Portal", "Brand-scoped sales charts, automated ranking alerts by category contact and FTP/e-mail PO/SO.", "vendor", "B2B PARTNER", "VendorPortal", "Commerce, POS & Brand Partners"),

        // ── Governance, Assets, IT/Security & People ─────────────────────────
        new(AccountPortal.AssetAdmin, "ASSETS", "Fixed Asset Management", "Separate portal for ACs, computers, POS hardware, store fixtures, AMC contracts & maintenance.", "assets", "SEPARATE PORTAL", "AssetsPortal", "Assets, Governance & People"),
        new(AccountPortal.SecurityIt, "SECURITY", "IT, Security & AI Vision", "In-store footfall positioning, object detection alerts and agent-based department request routing.", "security", "IT · SECURITY · AI", "SecurityItPortal", "Assets, Governance & People"),
        new(AccountPortal.ComplianceQuality, "COMPLIANCE", "CS Compliance & Quality (QC)", "Company Secretarial & statutory filing agenda plus inbound garment quality inspection.", "compliance", "CS · QC", "CompliancePortal", "Assets, Governance & People"),
        new(AccountPortal.Hr, "HRMS", "HR & Payroll (kapson_hrms)", "8-section Employee Master, recruitment, onboarding, attendance, leave, payroll, loans & org chart.", "hr", "PHASE 1 · BUILT", "HrPortal", "Assets, Governance & People"),
        new(AccountPortal.Employee, "ESS", "Employee Self-Service", "Staff profile, attendance & shifts, leave requests, payslips and reporting-manager approvals.", "ess", "STAFF · MOBILE", "EmployeePortal", "Assets, Governance & People")
    ];

    public static readonly AccountPortal[] ClientManageablePortals =
    [
        AccountPortal.Director,
        AccountPortal.Erp,
        AccountPortal.Finance,
        AccountPortal.SupplyChain,
        AccountPortal.Operations,
        AccountPortal.VisualMerchandising,
        AccountPortal.Projects,
        AccountPortal.Pos,
        AccountPortal.Marketing,
        AccountPortal.Vendor,
        AccountPortal.AssetAdmin,
        AccountPortal.SecurityIt,
        AccountPortal.ComplianceQuality,
        AccountPortal.Hr,
        AccountPortal.Employee
    ];
}

