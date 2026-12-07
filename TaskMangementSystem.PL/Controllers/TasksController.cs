
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Seed;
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
        private readonly IPermissionChecker _permissions;
        private readonly ICommentService _comments;
        private readonly IAttachmentService _attachments;

        public TasksController(
            ITaskService tasks,
            ITaskDependencyService dependencies,
            UserManager<ApplicationUser> userManager,
            IPermissionChecker permissions,
            ICommentService comments,
            IAttachmentService attachments)
        {
            _tasks = tasks;
            _dependencies = dependencies;
            _userManager = userManager;
            _permissions = permissions;
            _comments = comments;
            _attachments = attachments;
        }

        private string UserId => _userManager.GetUserId(User)!;

        // ---------- Create ----------

        [HttpGet]
        [Authorize(Policy = PermissionNames.TaskCreate)]
        public async Task<IActionResult> Create(int columnId)
        {
            var boardId = await _tasks.GetBoardIdByColumnAsync(columnId);
            if (boardId == null) return NotFound();

            var options = await BuildOptionsAsync(boardId.Value);
            if (options == null) return Forbid();

            return View("Form", new TaskFormViewModel
            {
                Input = new TaskInputViewModel { ColumnId = columnId },
                Options = options,
                CanAssign = await CanAssignAsync()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskCreate)]
        public async Task<IActionResult> Create(TaskFormViewModel model)
        {
            var boardId = await _tasks.GetBoardIdByColumnAsync(model.Input.ColumnId);
            if (boardId == null) return NotFound();

            if (ModelState.IsValid)
            {
                var assignees = await CanAssignAsync()
                    ? model.Input.AssigneeIds
                    : new List<string>();

                var result = await _tasks.CreateAsync(
                    TaskViewModelMapper.ToDraft(model.Input),
                    model.Input.LabelIds,
                    assignees,
                    UserId);

                if (result.Succeeded)
                    return RedirectToAction(nameof(Details), new { id = result.Value });

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Could not create the task.");
            }

            var options = await BuildOptionsAsync(boardId.Value);
            if (options == null) return Forbid();

            model.Options = options;
            model.CanAssign = await CanAssignAsync();

            return View("Form", model);
        }

        // ---------- Edit ----------

        [HttpGet]
        [Authorize(Policy = PermissionNames.TaskEdit)]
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
                IsEdit = true,
                CanAssign = await CanAssignAsync()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskEdit)]
        public async Task<IActionResult> Edit(TaskFormViewModel model)
        {
            var boardId = await _tasks.GetBoardIdByColumnAsync(model.Input.ColumnId);
            if (boardId == null) return NotFound();

            if (ModelState.IsValid)
            {
                var assignees = model.Input.AssigneeIds;

                if (!await CanAssignAsync())
                {
                    var current = await _tasks.GetForEditAsync(
                        model.Input.Id ?? 0,
                        UserId);

                    assignees = current?.Assignees
                        .Select(a => a.UserId)
                        .ToList() ?? new List<string>();
                }

                var result = await _tasks.UpdateAsync(
                    TaskViewModelMapper.ToDraft(model.Input),
                    model.Input.LabelIds,
                    assignees,
                    model.Input.RowVersion,
                    UserId);

                if (result.Succeeded)
                    return RedirectToAction(
                        nameof(Details),
                        new { id = model.Input.Id });

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Could not save the task.");
            }

            var options = await BuildOptionsAsync(boardId.Value);
            if (options == null) return Forbid();

            model.IsEdit = true;
            model.Options = options;
            model.CanAssign = await CanAssignAsync();

            return View("Form", model);
        }

        // ---------- Details ----------

        [HttpGet]
        [Authorize(Policy = PermissionNames.TaskView)]
        public async Task<IActionResult> Details(int id)
        {
            var model = await BuildDetailsAsync(id);
            if (model == null) return NotFound();

            return View(model);
        }

        // ---------- Archive / copy / move ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskDelete)]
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
        [Authorize(Policy = PermissionNames.TaskCreate)]
        public async Task<IActionResult> Copy(int id)
        {
            var result = await _tasks.CopyAsync(id, UserId);

            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Details), new { id });
            }

            return RedirectToAction(
                nameof(Details),
                new { id = result.Value });
        }

        [HttpGet]
        [Authorize(Policy = PermissionNames.TaskMove)]
        public async Task<IActionResult> MoveToProject(int id)
        {
            var task = await _tasks.GetForEditAsync(id, UserId);
            if (task == null) return NotFound();

            return View(new MoveTaskViewModel
            {
                TaskId = task.Id,
                TaskTitle = task.Title,
                Targets = TaskViewModelMapper.ToMoveTargets(
                    await _tasks.GetMoveTargetsAsync(UserId))
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskMove)]
        public async Task<IActionResult> MoveToProject(MoveTaskViewModel model)
        {
            var result = await _tasks.MoveToProjectAsync(
                model.TaskId,
                model.TargetColumnId,
                UserId);

            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(
                    nameof(MoveToProject),
                    new { id = model.TaskId });
            }

            return RedirectToAction(
                nameof(Details),
                new { id = model.TaskId });
        }

        // ---------- Checklist ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskEdit)]
        public async Task<IActionResult> AddChecklistItem(int taskId, string title)
        {
            var result = await _tasks.AddChecklistItemAsync(
                taskId,
                title,
                UserId);

            if (!result.Succeeded)
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskEdit)]
        public async Task<IActionResult> ToggleChecklistItem(int itemId, int taskId)
        {
            var result = await _tasks.ToggleChecklistItemAsync(itemId, UserId);

            if (!result.Succeeded)
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        // ---------- Custom fields ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskEdit)]
        public async Task<IActionResult> SetCustomFieldValue(
            int taskId,
            int customFieldId,
            string? value)
        {
            var result = await _tasks.SetCustomFieldValueAsync(
                taskId,
                customFieldId,
                value,
                UserId);

            if (!result.Succeeded)
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        // ---------- Dependencies ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskEdit)]
        public async Task<IActionResult> AddDependency(
            int taskId,
            int predecessorTaskId,
            string dependencyType = "FinishToStart",
            int lagMinutes = 0)
        {
            var result = await _dependencies.AddAsync(
                taskId,
                predecessorTaskId,
                dependencyType,
                lagMinutes,
                UserId);

            if (!result.Succeeded)
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskEdit)]
        public async Task<IActionResult> RemoveDependency(
            int taskId,
            int predecessorTaskId)
        {
            var result = await _dependencies.RemoveAsync(
                taskId,
                predecessorTaskId,
                UserId);

            if (!result.Succeeded)
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        // ---------- Helpers ----------

        private async Task<TaskFormOptionsViewModel?> BuildOptionsAsync(int boardId)
        {
            var data = await _tasks.GetFormOptionsAsync(boardId, UserId);
            if (data == null) return null;

            var (board, project, labels, users, sprints, milestones) = data.Value;

            return TaskViewModelMapper.ToFormOptions(
                board,
                project,
                labels,
                users,
                sprints,
                milestones);
        }

        private async Task<TaskDetailsViewModel?> BuildDetailsAsync(int taskId)
        {
            var data = await _tasks.GetDetailsAsync(taskId, UserId);
            if (data == null) return null;

            var (task, predecessors, successors, fields, allowedValues) = data.Value;

            var model = TaskViewModelMapper.ToDetailsViewModel(
                task,
                predecessors,
                successors,
                fields,
                allowedValues);

            // Comments
            model.Comments = await _comments.GetByTaskAsync(taskId);
            model.CurrentUserId = UserId;

            model.CanComment = await _permissions.HasPermissionAsync(
                UserId,
                PermissionNames.CommentCreate,
                workspaceId: task.Column.Board.Project.WorkspaceId);

            // Attachments
            model.Attachments = await _attachments.GetByTaskAsync(taskId);

            model.CanUploadAttachment = await _permissions.HasPermissionAsync(
                UserId,
                PermissionNames.AttachmentUpload,
                workspaceId: task.Column.Board.Project.WorkspaceId);

            model.CanEdit = await _permissions.HasPermissionAsync(
                UserId,
                PermissionNames.TaskEdit);

            model.CanCreate = await _permissions.HasPermissionAsync(
                UserId,
                PermissionNames.TaskCreate);

            model.CanMove = await _permissions.HasPermissionAsync(
                UserId,
                PermissionNames.TaskMove);

            model.CanArchive = await _permissions.HasPermissionAsync(
                UserId,
                PermissionNames.TaskDelete);

            return model;
        }

        private Task<bool> CanAssignAsync() =>
            _permissions.HasPermissionAsync(
                UserId,
                PermissionNames.TaskAssign);
    }
}