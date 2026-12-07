using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Planning;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Service;

public class MilestoneService : IMilestoneService
{
    private const int MaxNameLength = 200;
    private const int MaxDescriptionLength = 500;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IMilestoneRepository _milestoneRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IProjectRepository _projectRepository;

    public MilestoneService(
        IUnitOfWork unitOfWork,
        IMilestoneRepository milestoneRepository,
        ITaskItemRepository taskRepository,
        IProjectRepository projectRepository)
    {
        _unitOfWork = unitOfWork;
        _milestoneRepository = milestoneRepository;
        _taskRepository = taskRepository;
        _projectRepository = projectRepository;
    }

    public async Task<IReadOnlyList<MilestoneDto>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var milestones = await _milestoneRepository.GetByProjectAsync(projectId);
        if (milestones.Count == 0)
            return Array.Empty<MilestoneDto>();

        var counts = await GetTaskCountsAsync(projectId, cancellationToken);
        var projectName = await GetProjectNameAsync(projectId);

        return milestones
            .Select(m =>
            {
                counts.TryGetValue(m.Id, out var count);
                return new MilestoneDto(m.Id, m.ProjectId, projectName, m.Name, m.MilestoneDate,
                    m.Description, m.Status, count.Total, count.Completed);
            })
            .ToList();
    }

    public async Task<MilestoneDto?> GetAsync(int milestoneId, CancellationToken cancellationToken = default)
    {
        var milestone = await _milestoneRepository.GetByIdAsync(milestoneId);
        if (milestone == null)
            return null;

        var counts = await GetTaskCountsAsync(milestone.ProjectId, cancellationToken);
        counts.TryGetValue(milestone.Id, out var count);

        return new MilestoneDto(milestone.Id, milestone.ProjectId, await GetProjectNameAsync(milestone.ProjectId),
            milestone.Name, milestone.MilestoneDate, milestone.Description, milestone.Status, count.Total, count.Completed);
    }

    public async Task<ServiceResult<MilestoneDto>> CreateAsync(MilestoneInputDto input, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(input, null, cancellationToken);
        if (!validation.Succeeded)
            return ServiceResult<MilestoneDto>.Failure(validation.Error!);

        var milestone = new Milestone
        {
            ProjectId = input.ProjectId,
            Name = input.Name.Trim(),
            MilestoneDate = input.MilestoneDate,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
            Status = string.IsNullOrWhiteSpace(input.Status) ? PlanningStatuses.Pending : input.Status,
        };

        await _milestoneRepository.AddAsync(milestone);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new MilestoneDto(milestone.Id, milestone.ProjectId, await GetProjectNameAsync(milestone.ProjectId),
            milestone.Name, milestone.MilestoneDate, milestone.Description, milestone.Status, 0, 0);
        return ServiceResult<MilestoneDto>.Success(dto);
    }

    public async Task<ServiceResult<MilestoneDto>> UpdateAsync(int milestoneId, MilestoneInputDto input, CancellationToken cancellationToken = default)
    {
        var milestone = await _milestoneRepository.GetByIdAsync(milestoneId);
        if (milestone == null)
            return ServiceResult<MilestoneDto>.Failure("That milestone no longer exists.");

        var validation = await ValidateAsync(input, milestoneId, cancellationToken);
        if (!validation.Succeeded)
            return ServiceResult<MilestoneDto>.Failure(validation.Error!);

        milestone.Name = input.Name.Trim();
        milestone.MilestoneDate = input.MilestoneDate;
        milestone.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        milestone.Status = string.IsNullOrWhiteSpace(input.Status) ? milestone.Status : input.Status;

        _milestoneRepository.Update(milestone);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(milestoneId, cancellationToken) is { } dto
            ? ServiceResult<MilestoneDto>.Success(dto)
            : ServiceResult<MilestoneDto>.Failure("The milestone was saved but could not be read back.");
    }

    public async Task<ServiceResult> ChangeStatusAsync(int milestoneId, string status, CancellationToken cancellationToken = default)
    {
        if (!PlanningStatuses.IsValidMilestoneStatus(status))
            return ServiceResult.Failure("That milestone status is not supported.");

        var milestone = await _milestoneRepository.GetByIdAsync(milestoneId);
        if (milestone == null)
            return ServiceResult.Failure("That milestone no longer exists.");

        milestone.Status = status;
        _milestoneRepository.Update(milestone);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int milestoneId, CancellationToken cancellationToken = default)
    {
        var milestone = await _milestoneRepository.GetByIdAsync(milestoneId);
        if (milestone == null)
            return ServiceResult.Failure("That milestone no longer exists.");

        // TaskItem.MilestoneId is DeleteBehavior.Restrict, so the tasks have to be detached first
        var attachedTasks = await _taskRepository.Query(true).CountAsync(t => t.MilestoneId == milestoneId, cancellationToken);
        if (attachedTasks > 0)
            return ServiceResult.Failure($"This milestone still has {attachedTasks} task(s) attached. Move them to another milestone before deleting it.");

        _milestoneRepository.Remove(milestone);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private async Task<ServiceResult> ValidateAsync(MilestoneInputDto input, int? excludeMilestoneId, CancellationToken cancellationToken)
    {
        if (input.ProjectId <= 0)
            return ServiceResult.Failure("Choose the project the milestone belongs to.");

        if (await _projectRepository.GetByIdAsync(input.ProjectId) == null)
            return ServiceResult.Failure("That project was not found.");

        if (string.IsNullOrWhiteSpace(input.Name))
            return ServiceResult.Failure("Give the milestone a name.");

        if (input.Name.Trim().Length > MaxNameLength)
            return ServiceResult.Failure($"The milestone name cannot be longer than {MaxNameLength} characters.");

        if (input.MilestoneDate == default)
            return ServiceResult.Failure("Choose the milestone date.");

        if (!string.IsNullOrWhiteSpace(input.Description) && input.Description.Length > MaxDescriptionLength)
            return ServiceResult.Failure($"The description cannot be longer than {MaxDescriptionLength} characters.");

        if (!string.IsNullOrWhiteSpace(input.Status) && !PlanningStatuses.IsValidMilestoneStatus(input.Status))
            return ServiceResult.Failure("That milestone status is not supported.");

        if (await _milestoneRepository.NameExistsInProjectAsync(input.ProjectId, input.Name.Trim(), excludeMilestoneId))
            return ServiceResult.Failure("A milestone with that name already exists in this project.");

        return ServiceResult.Success();
    }

    private async Task<Dictionary<int, (int Total, int Completed)>> GetTaskCountsAsync(int projectId, CancellationToken cancellationToken)
    {
        var rows = await _taskRepository.Query(true)
            .Where(t => t.Column.Board.ProjectId == projectId && t.MilestoneId != null && !t.IsArchived)
            .GroupBy(t => t.MilestoneId!.Value)
            .Select(g => new
            {
                MilestoneId = g.Key,
                Total = g.Count(),
                Completed = g.Count(t => t.CompletedAt != null),
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => r.MilestoneId, r => (r.Total, r.Completed));
    }

    private async Task<string> GetProjectNameAsync(int projectId)
    {
        var project = await _projectRepository.GetByIdAsync(projectId);
        return project?.Name ?? string.Empty;
    }
}
