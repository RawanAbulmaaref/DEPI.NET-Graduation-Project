# Part 2 backend additions (Repository / Interface / Service)

Entities covered: SavedFilter, Webhook, WebhookEvent, AutomationRule, AutomationRuleLabel,
AutomationRuleColumn, DashboardWidget, SystemSetting.

DAL
- Interfaces/: ISavedFilterRepository, IWebhookRepository, IWebhookEventRepository, IAutomationRuleRepository,
  IAutomationRuleLabelRepository, IAutomationRuleColumnRepository, IDashboardWidgetRepository, ISystemSettingRepository
- Repositories/: the 8 matching implementations (all inherit GenericRepository<T>)
- Configurations/: SavedFilter, Webhook, WebhookEvent, AutomationRule, DashboardWidget (were missing)
- DependencyInjection.cs: 8 new AddScoped lines

BLL
- DTOs/: AutomationConstants (triggers, actions, event names, sharing scopes, widget types), SavedFilterDtos,
  WebhookDtos, AutomationRuleDtos, DashboardWidgetDtos
- Interfaces/ + Service/: SavedFilterService, WebhookService, AutomationRuleService, DashboardWidgetService
- Service/SystemSettingService.cs now uses ISystemSettingRepository (same public behaviour)
- DependencyInjection.cs: 4 new AddScoped lines

Run after pulling:  dotnet ef migrations add Part2Configurations -p TaskManagementSystem.DAL -s TaskMangementSystem.PL
(adds max lengths + unique indexes on WebhookEvents(WebhookId,EventName) and DashboardWidgets(UserId,WidgetType))

## PL (screens)
- Controllers: AutomationController, WebhookController, SavedFilterController, DashboardController (+ ProjectScopedController base)
- Home now shows the widgets the user chose; "Customize" opens Dashboard/Customize
- Views: Automation (Index, Form), Webhook (Index, Form), SavedFilter (Index, Form), Dashboard/Customize, Home/Index,
  Shared/_ProjectPicker + _AutomationTabs
- ViewModels/ProjectScopeViewModels.cs, wwwroot/css/automation.css, wwwroot/js/automation-form.js, wwwroot/js/dashboard-customize.js
- _Layout.cshtml: Automation is now live; added Webhooks and Saved filters links
- System settings screen is the existing Admin > System settings (backed by SystemSettingService/Repository)
- BLL extra: IProjectPickerService (project dropdown) and AutomationRuleService.GetFormOptionsAsync
