using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;
using TaskMangementSystem.PL.Mappers;

namespace TaskMangementSystem.PL.Controllers
{
    [Authorize]
    public class BoardController : Controller
    {
        private readonly IBoardService _boards;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;
        private readonly IPermissionChecker _permissions;

        public BoardController(IBoardService boards, UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env, IPermissionChecker permissions)
        {
            _boards = boards;
            _userManager = userManager;
            _env = env;
            _permissions = permissions;
        }

        private string UserId => _userManager.GetUserId(User)!;

        // /Board or /Board/Index/5 or /Board?projectId=3
        [HttpGet]
        [Authorize(Policy = PermissionNames.TaskView)]
        public async Task<IActionResult> Index(int? id, int? projectId)
        {
            int? boardId;

            if (projectId.HasValue)
            {
                boardId = await _boards.GetFirstBoardIdForProjectAsync(
                    projectId.Value,
                    UserId);

                if (boardId == null)
                    return NotFound();
            }
            else
            {
                boardId = id ?? await _boards.GetDefaultBoardIdAsync(UserId);
            }

            if (boardId == null)
                return View("Empty");

            var data = await _boards.GetBoardAsync(boardId.Value, UserId);

            if (data == null)
                return NotFound();

            var (board, project, tasks) = data.Value;
            var model = TaskViewModelMapper.ToBoardViewModel(board, project, tasks);
            model.CanCreate = await _permissions.HasPermissionAsync(UserId, PermissionNames.TaskCreate);
            model.CanMove = await _permissions.HasPermissionAsync(UserId, PermissionNames.TaskMove);
            return View(model);
        }

        [HttpGet]
        [Authorize(Policy = PermissionNames.TaskView)]
        public async Task<IActionResult> Data(int? id)
        {
            var boardId = id ?? await _boards.GetDefaultBoardIdAsync(UserId);

            if (boardId == null)
                return NotFound();

            var data = await _boards.GetBoardAsync(boardId.Value, UserId);

            if (data == null)
                return NotFound();

            var (board, project, tasks) = data.Value;

            return Json(
                TaskViewModelMapper.ToBoardViewModel(board, project, tasks));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TaskMove)]
        public async Task<IActionResult> Move(int taskId, int columnId, int position)
        {
            var result = await _boards.MoveTaskAsync(
                taskId,
                columnId,
                position,
                UserId);

            return Json(new
            {
                success = result.Succeeded,
                error = result.Error
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDemo()
        {
            if (!_env.IsDevelopment())
                return NotFound();

            var boardId = await _boards.CreateDemoBoardAsync(UserId);

            return RedirectToAction(nameof(Index), new { id = boardId });
        }
    }
}