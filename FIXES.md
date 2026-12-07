# Merge repair notes

The merged solution now builds with 0 errors and 0 warnings and runs.
`dotnet build TaskMangementSystem.slnx` and `dotnet run --project TaskMangementSystem.PL`.

## What was restored (your work, put back)
- BLL/Common: DurationFormat, PlanningStatuses, AutomationTriggerTypes, AutomationActionTypes, WebhookEventNames
- BLL/DTOs/Dashboard/DashboardDtos.cs (5 DTOs), BLL/DTOs/Lookup/LookupDtos.cs (6 DTOs)
- 12 interfaces in BLL/Interfaces (Dashboard, DashboardWidget, Milestone, Sprint, SprintMetrics,
  TimeTracking, Gantt, Lookup, AutomationRule, AutomationEngine, Webhook, WebhookDispatch)
- 7 DAL interfaces + 7 repositories (AutomationRule, AutomationRuleColumn, AutomationRuleLabel,
  DashboardWidget, TimeEntry, Webhook, WebhookEvent)
- PL/Models/TaskFlowFormModels.cs (5 form models)
- PL/wwwroot/js/charts.js, gantt.js, timer.js (in the main js folder with the rest of the scripts)
- PL/Services/AutomationRuleWorker.cs (registered with AddHostedService)
- DAL/Seed/DemoDataSeeder.cs

## What was changed
- Your 12 services + 3 DTO files: missing `using` lines, namespace fixes. Logic untouched.
- ServiceResult: added `Success`/`Failure` aliases so existing call sites keep working.
- Your 7 controllers: imports; Dashboard and TimeTracking now use `ICurrentUserService.UserId`.
- BLL/DependencyInjection.cs and DAL/DependencyInjection.cs: registrations for the 12 services and 7 repositories.
- Views/_ViewImports.cshtml: `@using` for the BLL namespaces, so views compile without editing each file.
- Views/Shared/_Layout.cshtml: nav now links your screens (Dashboard, Milestones, Sprints, Gantt,
  Time Tracking, Reports, Automation, Webhooks). Projects and Settings stay disabled placeholders.
- Your 21 views: `_TaskFlowLayout` -> `_Layout`.
- Milestones/_FormFields.cshtml: status label via PlanningStatuses.LabelFor.
- Program.cs: hosted service + demo seed.
- AccountController: a new account gets its own sample workspace on sign-up, so every screen has data
  the first time you log in.
- Deleted BLL/Common/OperationResult.cs (nothing used it; ServiceResult is the one result type).

## Not touched
The other four students' projects, namespaces and features are unchanged apart from the DI
registrations, the nav entries, the shared layout and the seed additions.

## Stylesheets (added later)
- Restored her six stylesheets into wwwroot/css as shell.css, taskflow.css, planning.css,
  automation.css and panel.css (unified.css left out: it re-styled the shell with !important and
  duplicated rules the other files already carry).
- They load only on her screens (Dashboard, Milestones, Sprints, Gantt, TimeTracking,
  AutomationRules, Webhooks), after the team's stylesheets, from a controller check in _Layout.
  The team's tf-shell.css and theme.css are untouched.
- planning.css had its shell-level rules (body, .app-sidebar, .app-main, .topbar, .page, .page-head,
  .brand, .side-nav, .workspace-card) stripped so it cannot override the team shell; its component
  rules and its :root variables are unchanged.
- Added a small phone-width block at the end of taskflow.css: page-head wraps, tables scroll
  horizontally instead of squeezing, the milestone row wraps its controls, split collapses to one
  column. Desktop layout is untouched by it.
- Gantt: gantt.js now opens in Week view, so the axis covers the project's real dates.
