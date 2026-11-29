# 14 — IT Security, CS Compliance & Quality

> Scope Doc §2.4 (IT: security alerts, customer tracking, object detection · Security: customer positioning / footfall · CS + Filing: basic agenda), Table 8 (Quality — details to be gathered; System tracking: agent-based routing to the relevant department), §3.1 (Security & AI inbound, Statutory filing outbound), §4.5.

---

## 1. Purpose & users
Three small governance modules sharing one screen pattern:
- **Security & footfall** — store camera/AI events and footfall counts (feeds conversion in 07).
- **Request router** — any store request is auto-classified and routed only to the right department.
- **CS compliance & Quality** — statutory filing calendar and inbound garment lot QC.

**Users:** IT/security, Company Secretary, QC team, store managers (raise requests).

## 2. What exists today
`/kapmanage/security`, `/kapmanage/compliance`: tables for security events, routing tickets, filings, QC checks, with simple status buttons.

## 3. Navigation
`Security & Footfall` · `Store Requests (Router)` · `Statutory Filings` · `Quality Inspections`.

## 4. KPIs (clickable)
| ID | Tile | Click |
|---|---|---|
| G-01 | Footfall today (chain) | Footfall by store |
| G-02 | High-severity security alerts | Alerts list |
| G-03 | Open store requests (by department) | Router queue |
| G-04 | Filings due in 30 days | Filing calendar |
| G-05 | Overdue filings | Filing calendar filtered |
| G-06 | QC lots on hold | QC list |

Charts: hourly footfall vs bills (combo → hour; drives conversion), requests by department (donut → queue), QC defect rate by brand (bar → lots).

## 5. Screens
- **Footfall & alerts:** per store, zone, hour; AI object/positioning alerts with severity.
- **Request router:** free-text request → classifier → department (Assets, IT, VM, Merchandise, HR, Finance) → SLA tracking; feeds asset tickets (12).
- **Statutory filings:** MCA / GST / TCS / ROC calendar, owner, due date, status, document upload.
- **Quality inspections:** per inbound lot (from FinSys GRN, 03) — sample size, defects, grade, decision (Pass / Hold / Reject); Hold keeps the lot non-sellable.

## 6. Excel
Exports: footfall, alerts, requests, filings calendar, QC register.

## 7. Connections
→ 07 Ops (footfall → conversion, AI flaw alerts), → 12 Assets (asset tickets), ← 03 FinSys GRN lots for QC, → 03 FinSys lot hold/release, → 02 overdue filings alert.

## 8. Data model
Existing `SecurityEvents`, `RoutingTickets`, `StatutoryFilings`, `QualityChecks`; add `FootfallHourly`, `Departments`, `RoutingRules`, `FilingDocuments`.

## 9. Acceptance
1. Footfall feed for STR-CHD-01 makes conversion % appear in the Ops scorecard.
2. A QC "Hold" on a lot prevents it from being sold at POS.
