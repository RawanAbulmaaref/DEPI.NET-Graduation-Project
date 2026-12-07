using TaskManagementSystem.BLL.DTOs.TimeTracking;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ITimeTrackingService
{
    Task<TimeTrackingSummaryDto> GetSummaryAsync(string userId, DateOnly weekStart, CancellationToken cancellationToken = default);
    Task<RunningTimerDto?> GetRunningTimerAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeEntryDto>> GetTaskEntriesAsync(int taskId, CancellationToken cancellationToken = default);
    Task<ServiceResult<TimeEntryDto>> StartTimerAsync(string userId, int taskId, CancellationToken cancellationToken = default);
    Task<ServiceResult<TimeEntryDto>> StopTimerAsync(string userId, CancellationToken cancellationToken = default);
    Task<ServiceResult<TimeEntryDto>> AddManualEntryAsync(string userId, TimeEntryInputDto input, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteEntryAsync(string userId, int timeEntryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EstimateVsActualDto>> GetEstimateVsActualAsync(int projectId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimesheetRowDto>> GetTimesheetAsync(string userId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default);
    Task<TimesheetExportDto> ExportTimesheetCsvAsync(string userId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default);
}
