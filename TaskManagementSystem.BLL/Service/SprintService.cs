using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Planning;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Service;

public class SprintService : ISprintService
{
    private const int MaxNameLength = 100;
    private const int MaxGoalLength = 500;

    private readonly IUnitOfWork _unitOfWork;
    private readonly ISprintRepository _sprintRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IProjectRepository _projectRepository;

    public SprintService(
        IUnitOfWork unitOfWork,
        ISprintRepository sprintRepository,
        ITaskItemRepository taskRepository,
        IProjectRepository projectRepository)
    {
        _unitOfWork = unitOfWork;
        _sprintRepository = sprintRepository;
        _taskRepository = taskRepository;
        _projectRepository = projectRepository;
    }

    public async Task<IReadOnlyList<SprintDto>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var sprints = await _sprintRepository.GetByProjectAsync(projectId);
        if (sprints.Count == 0)
            return Array.Empty<SprintDto>();

        var stats = await GetSprintStatsAsync(projectId, cancellationToken);
        var projectName = await GetProjectNameAsync(projectId);

        return sprints
            .Select(s =>
            {
                stats.TryGetValue(s.Id, out var stat);
                return new SprintDto(s.Id, s.ProjectId, projectName, s.Name, s.StartDate, s.EndDate, s.Goal,
                    stat.Total, stat.Completed, stat.EstimatedHours);
            })
            .ToList();
    }

    public async Task<SprintDto?> GetAsync(int sprintId, CancellationToken cancellationToken = default)
    {
        var sprint = await _sprintRepository.GetByIdAsync(sprintId);
        if (sprint == null)
            return null;

        var stats = await GetSprintStatsAsync(sprint.ProjectId, cancellationToken);
        stats.TryGetValue(sprint.Id, out var stat);

        return new SprintDto(sprint.Id, sprint.ProjectId, await GetProjectNameAsync(sprint.ProjectId), sprint.Name,
            sprint.StartDate, sprint.EndDate, sprint.Goal, stat.Total, stat.Completed, stat.EstimatedHours);
    }

    public async Task<SprintDto?> GetCurrentAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var sprint = await _sprintRepository.GetCurrentAsync(projectId, DateOnly.FromDateTime(DateTime.UtcNow));
        return sprint == null ? null : await GetAsync(sprint.Id, cancellationToken);
    }

    public async Task<ServiceResult<SprintDto>> CreateAsync(SprintInputDto input, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(input, null, cancellationToken);
        if (!validation.Succeeded)
            return ServiceResult<SprintDto>.Failure(validation.Error!);

        var sprint = new Sprint
        {
            ProjectId = input.ProjectId,
            Name = input.Name.Trim(),
            StartDate = input.StartDate,
            EndDate = input.EndDate,
            Goal = string.IsNullOrWhiteSpace(input.Goal) ? null : input.Goal.Trim(),
        };

        await _sprintRepository.AddAsync(sprint);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new SprintDto(sprint.Id, sprint.ProjectId, await GetProjectNameAsync(sprint.ProjectId), sprint.Name,
            sprint.StartDate, sprint.EndDate, sprint.Goal, 0, 0, 0);
        return ServiceResult<SprintDto>.Success(dto);
    }

    public async Task<ServiceResult<SprintDto>> UpdateAsync(int sprintId, SprintInputDto input, CancellationToken cancellationToken = default)
    {
        var sprint = await _sprintRepository.GetByIdAsync(sprintId);
        if (sprint == null)
            return ServiceResult<SprintDto>.Failure("That sprint no longer exists.");

        var validation = await ValidateAsync(input, sprintId, cancellationToken);
        if (!validation.Succeeded)
            return ServiceResult<SprintDto>.Failure(validation.Error!);

        sprint.Name = input.Name.Trim();
        sprint.StartDate = input.StartDate;
        sprint.EndDate = input.EndDate;
        sprint.Goal = string.IsNullOrWhiteSpace(input.Goal) ? null : input.Goal.Trim();

        _sprintRepository.Update(sprint);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(sprintId, cancellationToken) is { } dto
            ? ServiceResult<SprintDto>.Success(dto)
            : ServiceResult<SprintDto>.Failure("The sprint was saved but could not be read back.");
    }

    public async Task<ServiceResult> DeleteAsync(int sprintId, CancellationToken cancellationToken = default)
    {
        var sprint = await _sprintRepository.GetByIdAsync(sprintId);
        if (sprint == null)
            return ServiceResult.Failure("That sprint no longer exists.");

        // TaskItem.SprintId is DeleteBehavior.Restrict, so tasks have to be moved to the backlog first
        var attachedTasks = await _taskRepository.Query(true).CountAsync(t => t.SprintId == sprintId, cancellationToken);
        if (attachedTasks > 0)
            return ServiceResult.Failure($"This sprint still has {attachedTasks} task(s). Move them to the backlog before deleting the sprint.");

        _sprintRepository.Remove(sprint);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private async Task<ServiceResult> ValidateAsync(SprintInputDto input, int? excludeSprintId, CancellationToken cancellationToken)
    {
        if (input.ProjectId <= 0)
            return ServiceResult.Failure("Choose the project the sprint belongs to.");

        if (await _projectRepository.GetByIdAsync(input.ProjectId) == null)
            return ServiceResult.Failure("That project was not found.");

        if (string.IsNullOrWhiteSpace(input.Name))
            return ServiceResult.Failure("Give the sprint a name.");

        if (input.Name.Trim().Length > MaxNameLength)
            return ServiceResult.Failure($"The sprint name cannot be longer than {MaxNameLength} characters.");

        if (input.StartDate == default || input.EndDate == default)
            return ServiceResult.Failure("Choose the sprint start and end dates.");

        if (input.EndDate < input.StartDate)
            return ServiceResult.Failure("The sprint end date cannot be before the start date.");

        if (!string.IsNullOrWhiteSpace(input.Goal) && input.Goal.Length > MaxGoalLength)
            return ServiceResult.Failure($"The sprint goal cannot be longer than {MaxGoalLength} characters.");

        if (await _sprintRepository.HasOverlapAsync(input.ProjectId, input.StartDate, input.EndDate, excludeSprintId))
            return ServiceResult.Failure("Those dates overlap another sprint in this project.");

        return ServiceResult.Success();
    }

    private async Task<Dictionary<int, (int Total, int Completed, double EstimatedHours)>> GetSprintStatsAsync(int projectId, CancellationToken cancellationToken)
    {
        var rows = await _taskRepository.Query(true)
            .Where(t => t.Column.Board.ProjectId == projectId && t.SprintId != null && !t.IsArchived)
            .GroupBy(t => t.SprintId!.Value)
            .Select(g => new
            {
                SprintId = g.Key,
                Total = g.Count(),
                Completed = g.Count(t => t.CompletedAt != null),
                EstimatedHours = g.Sum(t => t.EstimatedHours ?? 0),
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => r.SprintId, r => (r.Total, r.Completed, Math.Round(r.EstimatedHours, 2)));
    }

    private async Task<string> GetProjectNameAsync(int projectId)
    {
        var project = await _projectRepository.GetByIdAsync(projectId);
        return project?.Name ?? string.Empty;
    }
}
