using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ITaskDependencyService
{
    // "successor depends on predecessor". Both tasks must be in the same project, with no loops or duplicates.
    Task<ServiceResult> AddAsync(int successorTaskId, int predecessorTaskId, string dependencyType, int lagMinutes, string userId);

    Task<ServiceResult> RemoveAsync(int successorTaskId, int predecessorTaskId, string userId);
}
