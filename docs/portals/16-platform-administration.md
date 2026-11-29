# 16 — Platform Administration

> Scope Doc §4.4 (*usernames must never be based on a person's name*; group warehouses and stores), Table 16 (RBAC, audit trail, configurability without code change).
> Visual reference: VISPL FinSys sidebar **ADMINISTRATION** — User Management, Role Management, Audit Log, Year-End Close, Carry Forward, Reopen Year, System Settings, Vendor / B2B Portal (`012641`).

---

## 1. Purpose & users
Set up the company, locations, users, roles, channels and settings; see audit history; keep technical diagnostics out of business screens.

**Users:** Platform admin, IT.

## 2. What exists today
`/kapmanage/admin/*`: dashboard, clients & APIs (tenants), brands, stores, accounts, roles & permission matrix, unified audit log, infra health. Works, but mixes business setup with technical jargon.

## 3. Navigation
Sidebar **ADMINISTRATION** › `Company & Financial Year` · `Locations & Groups` (01) · `Brands` (01) · `Users` · `Roles & Access` · `Channels & Apps` (portal on/off, mobile/POS API switches) · `Notifications & E-mail` · `Import Log` · `Audit Log` · `System Settings` · `System Diagnostics` (IT only — the former 4-DB / outbox / M2M page).

## 4. KPIs (clickable)
| ID | Tile | Click |
|---|---|---|
| AD-01 | Active users (by portal) | Users filtered |
| AD-02 | Locked / disabled accounts | Users filtered |
| AD-03 | Logins today / failed | Audit filtered |
| AD-04 | Imports today (ok / failed rows) | Import log |
| AD-05 | System health | Diagnostics (IT only) |

## 5. Screens
- **Users:** opaque user IDs (validated non-name, §4.4), portal, location scope, brand scope (vendors), FY scope, roles, mobile access, lock/unlock, reset.
- **Roles & Access:** permission matrix per module; system roles protected.
- **Channels & Apps:** enable/disable portals and mobile/POS APIs per tenant (existing feature, business wording).
- **Notifications & E-mail:** templates, recipients per brand category (§7.3), schedules (17 §6).
- **System Diagnostics:** all technical content moved here.

## 6. Excel
Exports: users, roles matrix, audit log, import log. Imports: **I-11 locations**, **I-12 brands**, users (bulk create with generated opaque IDs).

## 7. Connections
Provides identity & scope to every portal; SSO to HRMS (13); lifecycle inbox from HRMS creates/disables accounts.

## 8. Acceptance
1. Creating user "Rahul Sharma" with ID `rahul.sharma` is rejected; `KPS-ERP-0109` accepted.
2. A store manager scoped to STR-CHD-01 sees only that store in POS, stock and KPIs.
3. No business screen shows the words listed in 00-README §4.
