using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class TaskDependencyService : ITaskDependencyService
{
    private static readonly string[] Types = { "FinishToStart", "StartToStart", "FinishToFinish", "StartToFinish" };

    private readonly IUnitOfWork _uow;
    private readonly ITaskDependencyRepository _dependencies;
    private readonly ITaskItemRepository _tasks;
    private readonly IBoardColumnRepository _columns;
    private readonly IBoardRepository _boards;
    private readonly IProjectRepository _projects;
    private readonly ActivityLogWriter _log;

    public TaskDependencyService(
        IUnitOfWork uow,
        ITaskDependencyRepository dependencies,
        ITaskItemRepository tasks,
        IBoardColumnRepository columns,
        IBoardRepository boards,
        IProjectRepository projects)
    {
        _uow = uow;
        _dependencies = dependencies;
        _tasks = tasks;
        _columns = columns;
        _boards = boards;
        _projects = projects;
        _log = new ActivityLogWriter(uow);
    }

    public async Task<ServiceResult> AddAsync(
        int successorTaskId, int predecessorTaskId, string dependencyType, int lagMinutes, string userId)
    {
        if (!Types.Contains(dependencyType)) return ServiceResult.Fail("Unknown dependency type.");
        if (lagMinutes < 0) return ServiceResult.Fail("Lag cannot be negative.");
        if (successorTaskId == predecessorTaskId) return ServiceResult.Fail("A task cannot depend on itself.");

        var successor = await _tasks.GetByIdAsync(successorTaskId);
        var predecessor = await _tasks.GetByIdAsync(predecessorTaskId);
        if (successor == null || predecessor == null || successor.IsArchived || predecessor.IsArchived)
            return ServiceResult.Fail("Task not found.");

        var successorProject = await TaskHelpers.GetProjectIdAsync(_columns, _boards, successor.ColumnId);
        var predecessorProject = await TaskHelpers.GetProjectIdAsync(_columns, _boards, predecessor.ColumnId);
        if (successorProject == null || successorProject != predecessorProject)
            return ServiceResult.Fail("Both tasks must belong to the same project.");

        if (!await _projects.CanAccessAsync(userId, successorProject.Value))
            return ServiceResult.Fail("You do not have access to these tasks.");

        if (await _dependencies.ExistsAsync(successorTaskId, predecessorTaskId))
            return ServiceResult.Fail("This dependency already exists.");

        if (await _dependencies.WouldCreateCycleAsync(successorTaskId, predecessorTaskId))
            return ServiceResult.Fail("This dependency would create a loop between the tasks.");

        await _dependencies.AddAsync(new TaskDependency
        {
            SuccessorTaskId = successorTaskId,
            PredecessorTaskId = predecessorTaskId,
            DependencyType = dependencyType,
            LagMinutes = lagMinutes
        });

        await _log.AddAsync(userId, successorProject, successor, ActivityActions.DependencyAdded,
            $"\"{successor.Title}\" now depends on \"{predecessor.Title}\"",
            newValues: new { PredecessorTaskId = predecessorTaskId, DependencyType = dependencyType, LagMinutes = lagMinutes });

        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RemoveAsync(int successorTaskId, int predecessorTaskId, string userId)
    {
        var dependency = await _dependencies.GetByIdAsync(successorTaskId, predecessorTaskId);
        if (dependency == null) return ServiceResult.Fail("Dependency not found.");

        var successor = await _tasks.GetByIdAsync(successorTaskId);
        if (successor == null) return ServiceResult.Fail("Task not found.");

        var projectId = await TaskHelpers.GetProjectIdAsync(_columns, _boards, successor.ColumnId);
        if (projectId == null || !await _projects.CanAccessAsync(userId, projectId.Value))
            return ServiceResult.Fail("You do not have access to these tasks.");

        _dependencies.Remove(dependency);

        await _log.AddAsync(userId, projectId, successor, ActivityActions.DependencyRemoved,
            $"Removed a dependency of \"{successor.Title}\"",
            oldValues: new { PredecessorTaskId = predecessorTaskId });

        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
