```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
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

        public BoardController(
            IBoardService boards,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _boards = boards;
            _userManager = userManager;
            _env = env;
        }

        private string UserId => _userManager.GetUserId(User)!;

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

            return View(
                TaskViewModelMapper.ToBoardViewModel(board, project, tasks));
        }

        [HttpGet]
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
        public async Task<IActionResult> Move(
            int taskId,
            int columnId,
            int position)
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
```
