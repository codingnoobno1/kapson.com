namespace Vispl_Kapson.Contracts.Auth;

public sealed record PermissionDefinitionDto(
    string Key,
    string Group,
    string Name,
    string Description,
    AccountPortal Portal);

/// <summary>
/// Unified Enterprise RBAC permission catalog covering all 16 portals from
/// Kapsons Retail ERP Scope Document + VISPL FinSys + kapson_hrms.
/// </summary>
public static class EnterprisePermissionCatalog
{
    public static readonly IReadOnlyList<PermissionDefinitionDto> All =
    [
        // ── 01. Platform Admin ──────────────────────────────────────────────────────
        new("PLATFORM.TENANTS.MANAGE", "Platform", "Manage clients & domains", "Configure tenants, primary domains, routing and module entitlements.", AccountPortal.Platform),
        new("PLATFORM.STOREFRONT.MANAGE", "Storefront CMS", "Manage dynamic brands & themes", "Create/edit KapKids, Kap Men, Tommy Hilfiger, Puma storefronts and layouts.", AccountPortal.Platform),
        new("PLATFORM.STORES.MANAGE", "Storefront CMS", "Manage nearby stores", "Configure store directory, geo-coordinates, pincodes and dark-store flags.", AccountPortal.Platform),
        new("PLATFORM.ACCESS.MANAGE", "Security", "Manage enterprise accounts & roles", "Provision non-name accounts, custom roles, org scopes and mobile API gates.", AccountPortal.Platform),
        new("PLATFORM.AUDIT.VIEW", "Security", "View security audit log", "Inspect identity, role, mobile-access and configuration audit trails.", AccountPortal.Platform),
        new("PLATFORM.INFRA.VIEW", "Infrastructure", "View scalability & DB health", "Inspect 4-DB separation health, Redis/Memory cache status and K8s/VMSS readiness.", AccountPortal.Platform),

        // ── 02. Director Executive & Digital Analytics (kapson.com + KAPSONS NOW) ──
        new("DIR.EXECUTIVE.VIEW", "Executive", "View consolidated Director dashboard", "Access chain-wide revenue, week cover, forecast vs target and brand rankings.", AccountPortal.Director),
        new("DIR.DIGITAL.VIEW", "Digital & Dark Stores", "View kapson.com & KAPSONS NOW analytics", "Monitor online orders, dark-store 30-min dispatch SLAs and digital conversion.", AccountPortal.Director),
        new("DIR.APPROVALS.MANAGE", "Approvals", "Approve Projects, VM & executive escalations", "Sign off on store openings, AI window reviews and replenishment overrides.", AccountPortal.Director),

        // ── 03. Retail ERP (Merchandise, Procurement & Inventory) ──────────────────
        new("ERP.DASHBOARD.VIEW", "Overview", "View executive ERP dashboard", "Open consolidated merchandise, procurement and inventory dashboards.", AccountPortal.Erp),
        new("MERCH.MASTERS.VIEW", "Merchandise", "View garment & brand masters", "Read brands, seasons, colours, size sets, HSN/SAC and 7-section Item Master.", AccountPortal.Erp),
        new("MERCH.MASTERS.MANAGE", "Merchandise", "Manage garment & brand masters", "Create/edit styles, colour×size SKU matrices, brand mappings and own-brand EAN series.", AccountPortal.Erp),
        new("PROC.PO.VIEW", "Procurement", "View purchase orders & brand SOs", "Inspect store-wise POs, MOQs and FTP/e-mail extracted Sales Orders.", AccountPortal.Erp),
        new("PROC.PO.MANAGE", "Procurement", "Create & release POs", "Generate POs, import brand Excel files and manage ±tolerance rules.", AccountPortal.Erp),
        new("PROC.GRN.POST", "Procurement", "Scan gate pass & post GRN / PI", "Perform goods receipt, 3-way match on basic rate & MRP, and lot generation.", AccountPortal.Erp),
        new("INV.STOCK.VIEW", "Inventory", "View stock summary & FIFO lots", "Read warehouse/store on-hand stock, reorder alerts and over-max levels.", AccountPortal.Erp),
        new("INV.STOCK.ADJUST", "Inventory", "Stock transfers, issues & adjustments", "Post Opening Stock, Material Issue, Stock Adjustment and Inter-Store Transfers.", AccountPortal.Erp),
        new("INV.REPLENISH.CONTROL", "Replenishment", "Control auto-replenishment & IST", "Configure min/max, replenishment window and 45-day IST rules (KAPSONS control only).", AccountPortal.Erp),

        // ── 04. Accounts, Finance & Budgets (VISPL FinSys) ─────────────────────────
        new("FIN.COA.MANAGE", "Finance (FinSys)", "Manage Chart of Accounts & Currency", "Maintain hierarchical CoA, multi-currency FX rates, tax codes and cost centres.", AccountPortal.Finance),
        new("FIN.VOUCHERS.POST", "Finance (FinSys)", "Post & approve vouchers & auto TCS", "Create/post Journal, Payment, Receipt, Purchase bills (auto TCS) and GRNI entries.", AccountPortal.Finance),
        new("FIN.BUDGETS.MANAGE", "Budgets", "Manage seasonal buying budgets", "Define brand/category buying budgets linked to demand forecasting.", AccountPortal.Finance),
        new("FIN.REPORTS.VIEW", "Finance (FinSys)", "View Balance Sheet, P&L & Cash Flow", "Run IFRS-aligned statements, Trial Balance, AR/AP ageing and Tax reports.", AccountPortal.Finance),
        new("FIN.YEAREND.CLOSE", "Finance (FinSys)", "Year-End Close & Reopen", "Execute carry-forward and financial-year lock/reopen operations.", AccountPortal.Finance),

        // ── 05. Supply Chain, WMS & Own-Brand Production ───────────────────────────
        new("SCM.WAREHOUSE.VIEW", "Warehouse & Logistics", "View warehouse/store groups & inbound", "Monitor warehouse-store clusters, gate passes and transfer queues.", AccountPortal.SupplyChain),
        new("SCM.IST.EXECUTE", "Warehouse & Logistics", "Execute 45-day IST & auto-PO queue", "Run 45-day location eligibility screener and dispatch Inter-Store Transfers.", AccountPortal.SupplyChain),
        new("SCM.PRODUCTION.MANAGE", "Own-Brand Production", "Plan own-brand production & EAN series", "Generate category-wise EAN/SKU series and record direct no-PO manufacturer bills.", AccountPortal.SupplyChain),
        new("SCM.QUOTATIONS.MANAGE", "Quotations & Orders", "Manage supplier quotations & orders", "Compare vendor quotes and process wholesale/store order allocations.", AccountPortal.SupplyChain),

        // ── 06. Store Operations & Mobile KPIs ─────────────────────────────────────
        new("OPS.KPI.VIEW", "Store Operations", "View store & chain KPIs", "Track daily, weekly and yearly targets, push/pull and AI flaw alerts.", AccountPortal.Operations),
        new("OPS.TARGETS.MANAGE", "Store Operations", "Manage targets & flaw alert actions", "Set store targets, resolve AI flaw alerts and publish mobile operational bulletins.", AccountPortal.Operations),
        new("OPS.REPLENISH.APPROVE", "Store Operations", "Control auto-replenishment & IST", "Approve buyer-review exceptions and govern KAPSONS-only auto-replenishment switches.", AccountPortal.Operations),

        // ── 07. Visual Merchandising & PSPD Studio ─────────────────────────────────
        new("VM.PSPD.VIEW", "Visual Merchandising", "View PSPD analytics", "Analyze Per Square Foot Per Day profit by store, category, sub-category, product & brand.", AccountPortal.VisualMerchandising),
        new("VM.PSPD.MANAGE", "Visual Merchandising", "Configure store layouts & PSPD rules", "Define floor sq-ft allocations per brand and grade store locations.", AccountPortal.VisualMerchandising),
        new("VM.OUTFITS.APPROVE", "Studio Workflows", "Approve mannequin outfits & AI windows", "Review mannequin outfit submissions (replacing WhatsApp) and AI window comparisons.", AccountPortal.VisualMerchandising),

        // ── 08. Business Development & New-Store Projects ──────────────────────────
        new("BD.LOCATION.MANAGE", "Business Development", "Manage BD location research", "Record country/state/city scientific studies, photos, AI fit scores and reminders.", AccountPortal.Projects),
        new("PROJ.OPENING.MANAGE", "Projects", "Manage new-store opening checkpoints", "Track post-construction milestones, weekly tasks and 12-week AI/Director handover.", AccountPortal.Projects),

        // ── 09. Store & Touch POS ──────────────────────────────────────────────────
        new("POS.BILLING.SELL", "Counter POS", "Retail billing & FIFO scan", "Scan EAN/barcode, handle dual-MRP pop-up and issue retail invoices.", AccountPortal.Pos),
        new("POS.RETURNS.PROCESS", "Counter POS", "Normal, exchange & damaged returns", "Verify returned garment items and process exchanges or credit notes.", AccountPortal.Pos),
        new("POS.PROMOS.APPLY", "Campaigns & CRM", "Apply loyalty & scheme discounts", "Redeem loyalty points and apply Fashion vs Core scheme campaigns.", AccountPortal.Pos),
        new("POS.SHIFT.CLOSE", "Counter POS", "Close POS shift & cash handover", "Reconcile counter cash/UPI/card totals and submit end-of-day shift.", AccountPortal.Pos),

        // ── 10. CRM Loyalty & Marketing Campaigns ──────────────────────────────────
        new("MKT.LOYALTY.MANAGE", "CRM & Loyalty", "Manage customer loyalty tiers & points", "Configure Silver/Gold/Platinum tiers, earn/burn rules and wallet credits.", AccountPortal.Marketing),
        new("MKT.CAMPAIGNS.MANAGE", "Promotions & Schemes", "Manage festival & Core/Fashion schemes", "Create promotions enforcing higher Fashion discounts and protected Core caps.", AccountPortal.Marketing),

        // ── 11. Vendor / B2B Brand Portal ──────────────────────────────────────────
        new("VENDOR.DASHBOARD.VIEW", "Brand Portal", "View own-brand sales & charts", "Access brand-scoped sales analytics and store performance charts.", AccountPortal.Vendor),
        new("VENDOR.RANKING.VIEW", "Brand Portal", "View brand ranking reports", "Inspect brand rankings and receive automated category contact alerts.", AccountPortal.Vendor),
        new("VENDOR.POSO.EXCHANGE", "Brand Portal", "Exchange PO & Sales Orders", "View KAPSONS POs, upload brand Excel files and submit Sales Orders.", AccountPortal.Vendor),

        // ── 12. Asset Management (Separate Portal per Scope Doc §2.4) ──────────────
        new("ASSET.REGISTRY.VIEW", "Fixed Assets", "View asset register", "Browse store & HQ fixed assets (ACs, computers, POS terminals, fixtures).", AccountPortal.AssetAdmin),
        new("ASSET.REGISTRY.MANAGE", "Fixed Assets", "Manage assets & maintenance", "Add/transfer assets, log maintenance tickets and track AMC schedules.", AccountPortal.AssetAdmin),

        // ── 13. IT, Security & AI Vision ───────────────────────────────────────────
        new("SEC.ALERTS.VIEW", "Security & Vision", "View footfall & object detection alerts", "Monitor customer positioning zones, footfall heatmaps and security alerts.", AccountPortal.SecurityIt),
        new("SEC.ROUTING.MANAGE", "System Tracking", "Manage agent-based request routing", "Triage and route inter-department requests so tickets reach the exact owning team.", AccountPortal.SecurityIt),

        // ── 14. CS Compliance & Quality (QC) ───────────────────────────────────────
        new("COMP.CS.MANAGE", "Company Secretarial", "Manage CS & statutory filing agenda", "Track MCA/ROC, GST/TCS statutory filings, board minutes and store licenses.", AccountPortal.ComplianceQuality),
        new("QC.INSPECT.MANAGE", "Quality Assurance", "Perform garment lot QC inspections", "Approve, hold or reject inbound brand and own-brand production lots.", AccountPortal.ComplianceQuality),

        // ── 15. HR & Payroll (Preserved from kapson_hrms) ──────────────────────────
        new("HR.DASHBOARD.VIEW", "General", "View HR dashboard", "Open the client HR dashboard and summary cards.", AccountPortal.Hr),
        new("EMPLOYEES.VIEW", "People", "View employees", "Search and read 8-section employee profiles and org chart.", AccountPortal.Hr),
        new("EMPLOYEES.CREATE", "People", "Create employees", "Create employee records and onboarding profiles.", AccountPortal.Hr),
        new("EMPLOYEES.EDIT", "People", "Edit employees", "Update employment, statutory and personal information.", AccountPortal.Hr),
        new("RECRUITMENT.VIEW", "Recruitment", "View recruitment", "View vacancies, candidates and onboarding pipelines.", AccountPortal.Hr),
        new("RECRUITMENT.MANAGE", "Recruitment", "Manage recruitment", "Publish openings on kapson.com/careers and progress applicants.", AccountPortal.Hr),
        new("ATTENDANCE.VIEW", "Workforce", "View attendance & shifts", "Read punches, exceptions, gate passes and shift rosters.", AccountPortal.Hr),
        new("ATTENDANCE.MANAGE", "Workforce", "Manage attendance & shifts", "Approve corrections, movements, gate passes and on-duty requests.", AccountPortal.Hr),
        new("LEAVE.VIEW", "Workforce", "View leave", "Read employee leave balances and requests.", AccountPortal.Hr),
        new("LEAVE.APPROVE", "Workforce", "Approve leave", "Approve, reject or return leave requests.", AccountPortal.Hr),
        new("PAYROLL.VIEW", "Payroll", "View payroll", "Read payroll runs, loans and salary registers.", AccountPortal.Hr),
        new("PAYROLL.MANAGE", "Payroll", "Manage payroll", "Generate payroll, manage loans and prepare bank transfer batches.", AccountPortal.Hr),
        new("PAYROLL.APPROVE", "Payroll", "Approve payroll", "Lock approved monthly payroll against regeneration.", AccountPortal.Hr),
        new("PAYROLL.TRANSFER", "Payroll", "Transfer salaries to bank", "Record bank transfers and download bank advice.", AccountPortal.Hr),
        new("REPORTS.VIEW", "Reports", "View HR reports", "Open HR, attendance, loan and salary reports.", AccountPortal.Hr),

        // ── 16. Employee Self-Service & Mobile App ─────────────────────────────────
        new("SELF.PROFILE.VIEW", "My Profile", "View own profile", "View personal and employment profile information.", AccountPortal.Employee),
        new("SELF.ATTENDANCE.VIEW", "Self Service", "View own attendance", "View attendance, shifts and exceptions on mobile.", AccountPortal.Employee),
        new("SELF.LEAVE.REQUEST", "Self Service", "Request leave", "Create or withdraw leave requests.", AccountPortal.Employee),
        new("SELF.PAYSLIP.VIEW", "Self Service", "View own payslips", "View and download personal payslips.", AccountPortal.Employee),
        new("TEAM.VIEW", "Manager", "View reporting team", "View direct reports and team status.", AccountPortal.Employee),
        new("TEAM.LEAVE.APPROVE", "Manager", "Approve team leave", "Approve or reject leave for direct reports.", AccountPortal.Employee)
    ];

    public static IReadOnlyList<PermissionDefinitionDto> ForPortal(AccountPortal portal) =>
        All.Where(p => p.Portal == portal).ToList();

    public static bool IsValid(string permissionKey, AccountPortal portal) =>
        All.Any(p => p.Portal == portal && string.Equals(p.Key, permissionKey, StringComparison.OrdinalIgnoreCase));
}

