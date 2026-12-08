using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TaskDependencyRepository : GenericRepository<TaskDependency>, ITaskDependencyRepository
{
    public TaskDependencyRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TaskDependency>> GetPredecessorsAsync(int taskId)
        => await _set.AsNoTracking()
            .Include(d => d.PredecessorTask)
            .Where(d => d.SuccessorTaskId == taskId)
            .ToListAsync();

    public async Task<IReadOnlyList<TaskDependency>> GetSuccessorsAsync(int taskId)
        => await _set.AsNoTracking()
            .Include(d => d.SuccessorTask)
            .Where(d => d.PredecessorTaskId == taskId)
            .ToListAsync();

    public async Task<IReadOnlyList<TaskDependency>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Where(d => d.SuccessorTask.Column.Board.ProjectId == projectId
                        && !d.SuccessorTask.IsArchived
                        && !d.PredecessorTask.IsArchived)
            .ToListAsync();

    public async Task<bool> ExistsAsync(int successorTaskId, int predecessorTaskId)
        => await _set.AnyAsync(d => d.SuccessorTaskId == successorTaskId
                                    && d.PredecessorTaskId == predecessorTaskId);

    public async Task<bool> WouldCreateCycleAsync(int successorTaskId, int predecessorTaskId)
    {
        if (successorTaskId == predecessorTaskId)
            return true;

        var visited = new HashSet<int> { predecessorTaskId };
        var frontier = new List<int> { predecessorTaskId };

        while (frontier.Count > 0)
        {
            var next = await _set.AsNoTracking()
                .Where(d => frontier.Contains(d.SuccessorTaskId))
                .Select(d => d.PredecessorTaskId)
                .Distinct()
                .ToListAsync();

            if (next.Contains(successorTaskId))
                return true;

            frontier = next.Where(visited.Add).ToList();
        }

        return false;
    }

    public async Task RemoveAllByTaskAsync(int taskId)
    {
        var items = await _set
            .Where(d => d.SuccessorTaskId == taskId || d.PredecessorTaskId == taskId)
            .ToListAsync();
        _set.RemoveRange(items);
    }
}