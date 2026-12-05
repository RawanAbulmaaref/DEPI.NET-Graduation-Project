using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.Domain.Entities;
using TaskMangementSystem.PL.Mappers;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers
{
    [Authorize]
    public class TasksController : Controller
    {
        private readonly ITaskService _tasks;
        private readonly ITaskDependencyService _dependencies;
        private readonly UserManager<ApplicationUser> _userManager;

        public TasksController(
            ITaskService tasks,
            ITaskDependencyService dependencies,
            UserManager<ApplicationUser> userManager)
        {
            _tasks = tasks;
            _dependencies = dependencies;
            _userManager = userManager;
        }

        private string UserId => _userManager.GetUserId(User)!;

        // ---------- Create ----------

        // /Tasks/Create?columnId=3
        [HttpGet]
        public async Task<IActionResult> Create(int columnId)
        {
            var boardId = await _tasks.GetBoardIdByColumnAsync(columnId);
            if (boardId == null) return NotFound();

            var options = await BuildOptionsAsync(boardId.Value);
            if (options == null) return Forbid();

            return View("Form", new TaskFormViewModel
            {
                Input = new TaskInputViewModel { ColumnId = columnId },
                Options = options
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TaskFormViewModel model)
        {
            var boardId = await _tasks.GetBoardIdByColumnAsync(model.Input.ColumnId);
            if (boardId == null) return NotFound();

            if (ModelState.IsValid)
            {
                var result = await _tasks.CreateAsync(
                    TaskViewModelMapper.ToDraft(model.Input), model.Input.LabelIds, model.Input.AssigneeIds, UserId);

                if (result.Succeeded)
                    return RedirectToAction(nameof(Details), new { id = result.Value });

                ModelState.AddModelError(string.Empty, result.Error ?? "Could not create the task.");
            }

            var options = await BuildOptionsAsync(boardId.Value);
            if (options == null) return Forbid();

            model.Options = options;
            return View("Form", model);
        }

        // ---------- Edit ----------

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var task = await _tasks.GetForEditAsync(id, UserId);
            if (task == null) return NotFound();

            var boardId = await _tasks.GetBoardIdByColumnAsync(task.ColumnId);
            var options = await BuildOptionsAsync(boardId!.Value);
            if (options == null) return Forbid();

            return View("Form", new TaskFormViewModel
            {
                Input = TaskViewModelMapper.ToInput(task),
                Options = options,
                IsEdit = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TaskFormViewModel model)
        {
            var boardId = await _tasks.GetBoardIdByColumnAsync(model.Input.ColumnId);
            if (boardId == null) return NotFound();

            if (ModelState.IsValid)
            {
                var result = await _tasks.UpdateAsync(
                    TaskViewModelMapper.ToDraft(model.Input), model.Input.LabelIds, model.Input.AssigneeIds,
                    model.Input.RowVersion, UserId);

                if (result.Succeeded)
                    return RedirectToAction(nameof(Details), new { id = model.Input.Id });

                ModelState.AddModelError(string.Empty, result.Error ?? "Could not save the task.");
            }

            var options = await BuildOptionsAsync(boardId.Value);
            if (options == null) return Forbid();

            model.IsEdit = true;
            model.Options = options;
            return View("Form", model);
        }

        // ---------- Details ----------

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var model = await BuildDetailsAsync(id);
            if (model == null) return NotFound();

            return View(model);
        }

        // JSON version of the details: lets you test the backend before the view exists
        [HttpGet]
        public async Task<IActionResult> DetailsData(int id)
        {
            var model = await BuildDetailsAsync(id);
            return model == null ? NotFound() : Json(model);
        }

        // ---------- Archive / copy / move ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Archive(int id, int boardId)
        {
            var result = await _tasks.ArchiveAsync(id, UserId);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Details), new { id });
            }

            return RedirectToAction("Index", "Board", new { id = boardId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Copy(int id)
        {
            var result = await _tasks.CopyAsync(id, UserId);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Details), new { id });
            }

            return RedirectToAction(nameof(Details), new { id = result.Value });
        }

        [HttpGet]
        public async Task<IActionResult> MoveToProject(int id)
        {
            var task = await _tasks.GetForEditAsync(id, UserId);
            if (task == null) return NotFound();

            return View(new MoveTaskViewModel
            {
                TaskId = task.Id,
                TaskTitle = task.Title,
                Targets = TaskViewModelMapper.ToMoveTargets(await _tasks.GetMoveTargetsAsync(UserId))
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveToProject(MoveTaskViewModel model)
        {
            var result = await _tasks.MoveToProjectAsync(model.TaskId, model.TargetColumnId, UserId);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(MoveToProject), new { id = model.TaskId });
            }

            return RedirectToAction(nameof(Details), new { id = model.TaskId });
        }

        // ---------- Checklist ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddChecklistItem(int taskId, string title)
        {
            var result = await _tasks.AddChecklistItemAsync(taskId, title, UserId);
            if (!result.Succeeded) TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleChecklistItem(int itemId, int taskId)
        {
            var result = await _tasks.ToggleChecklistItemAsync(itemId, UserId);
            if (!result.Succeeded) TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        // ---------- Custom fields ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetCustomFieldValue(int taskId, int customFieldId, string? value)
        {
            var result = await _tasks.SetCustomFieldValueAsync(taskId, customFieldId, value, UserId);
            if (!result.Succeeded) TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        // ---------- Dependencies ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddDependency(
            int taskId, int predecessorTaskId, string dependencyType = "FinishToStart", int lagMinutes = 0)
        {
            var result = await _dependencies.AddAsync(taskId, predecessorTaskId, dependencyType, lagMinutes, UserId);
            if (!result.Succeeded) TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveDependency(int taskId, int predecessorTaskId)
        {
            var result = await _dependencies.RemoveAsync(taskId, predecessorTaskId, UserId);
            if (!result.Succeeded) TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        // ---------- helpers ----------

        private async Task<TaskFormOptionsViewModel?> BuildOptionsAsync(int boardId)
        {
            var data = await _tasks.GetFormOptionsAsync(boardId, UserId);
            if (data == null) return null;

            var (board, project, labels, users, sprints, milestones) = data.Value;
            return TaskViewModelMapper.ToFormOptions(board, project, labels, users, sprints, milestones);
        }

        private async Task<TaskDetailsViewModel?> BuildDetailsAsync(int taskId)
        {
            var data = await _tasks.GetDetailsAsync(taskId, UserId);
            if (data == null) return null;

            var (task, predecessors, successors, fields, allowedValues) = data.Value;
            return TaskViewModelMapper.ToDetailsViewModel(task, predecessors, successors, fields, allowedValues);
        }
    }
}
