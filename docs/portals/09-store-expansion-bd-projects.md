# 09 — Store Expansion: Business Development → Projects → Operations

> Scope Doc §5.1 (*"Each hand-over carries its photos, targets and approvals forward so that nothing is re-entered"*), Table 8 (Projects mainly for Director; BD scientific analysis with reminders), §4.5 (AI location analysis), §2.4.

---

## 1. Purpose & users
One record per proposed store from first research to a live store, moving through three teams in a fixed order without re-entry.

**Users:** BD team, Projects team, Director (sign-offs), Ops (receives handover).

## 2. What exists today
`/kapmanage/projects` + director table: list of projects with stage, AI score, % complete, "Advance stage" button. No photos, no checkpoints list, no reminders, no handover creating a real store.

## 3. Navigation
Sidebar **EXPANSION** › `Pipeline` · `BD Studies` · `Project Checkpoints` · `Handovers`.

## 4. Dashboard KPIs (clickable)
| ID | Tile | Click |
|---|---|---|
| X-01 | Locations under BD study | Pipeline filtered BD |
| X-02 | Projects in build | Pipeline filtered Projects |
| X-03 | Checkpoints overdue | Checkpoint list overdue |
| X-04 | Awaiting Director sign-off | Approvals inbox (02) |
| X-05 | Stores handed over (FY) | Handovers |
| X-06 | Avg AI location score | Pipeline sorted by score |

Charts: pipeline funnel by stage (click → stage list); Gantt-style 12-week timeline per project (click → checkpoint).

## 5. Workflow
```mermaid
flowchart LR
    A["BD Study<br/>country → state → city → site<br/>photos · footfall · rent · AI score<br/>reminders to BD team"] -->|"Director approves site"| B["Projects<br/>weekly checkpoints & tasks<br/>photos per checkpoint<br/>AI-based approvals"]
    B -->|"Director approves opening"| C["Operations Handover<br/>targets · layout · staffing"]
    C --> D["Creates Location (Store)<br/>+ HRMS location & cost centre<br/>+ asset checklist (12)<br/>+ store targets (07)<br/>+ layout (08)"]
    C --> E["12 weeks post-handover:<br/>AI-based approvals continue"]
```

## 6. Screens
- **Pipeline board:** cards per site in columns BD / Projects / Handover / Live.
- **Site record (single record, three tabs):** BD (research, photos, AI score, reminders), Projects (checkpoints with owner, due date, photos, status), Handover (targets, layout, staff plan, opening date) — data entered once flows forward.
- **Handover action:** one click creates the store in Locations (01), syncs to HRMS (13), seeds asset checklist (12), targets (07) and layout (08).

## 7. Excel
Exports: pipeline, checkpoints, handover pack. Import: checkpoint templates (standard 12-week plan).

## 8. Connections
→ 01 Locations (new store), → 13 HRMS (location, cost centre), → 12 Assets (checklist), → 07 targets, → 08 layout, → 02 approvals.

## 9. Data model
`ExpansionSites` (stage, city, address, geo, AI score), `SitePhotos`, `ProjectCheckpoints`, `Reminders`, `Handovers`. Existing `StoreProjects` migrated.

## 10. Acceptance
1. Handing over "Amritsar Mall" creates store `STR-AMR-01`, visible in POS, kapson.com store locator, PO "deliver to", and HRMS locations.
2. Photos and targets captured in BD are visible on the handover without re-entry.
