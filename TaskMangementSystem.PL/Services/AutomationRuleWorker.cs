using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Services;

// Runs the due-date automation rules on a timer so they fire without anyone opening a page.
// Same idea as a cron job: it wakes up, asks the engine to run the rules that are due, and sleeps again.
public class AutomationRuleWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AutomationRuleWorker> _logger;

    public AutomationRuleWorker(IServiceScopeFactory scopeFactory, ILogger<AutomationRuleWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Give the app a moment to finish starting up before the first pass
        await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var engine = scope.ServiceProvider.GetRequiredService<IAutomationEngineService>();
                var result = await engine.RunDueDateRulesAsync(stoppingToken);

                if (result.HasActions)
                    _logger.LogInformation("Automation run: {Summary}", result.Summary);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                // A failing run must not stop the loop: log it and try again next time
                _logger.LogError(ex, "The automation rule worker failed this run.");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
