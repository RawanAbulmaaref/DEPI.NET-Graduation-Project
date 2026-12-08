using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskMangementSystem.PL.Services;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers
{
    // Every user manages his own filters. A filter can be tied to a project and shared with it.
    public class SavedFilterController : ProjectScopedController
    {
        private const string Permission = PermissionNames.ProjectView;
        private readonly ISavedFilterService _filters;

        public SavedFilterController(ISavedFilterService filters,
                                     IProjectPickerService picker,
                                     IPermissionChecker permissions,
                                     ICurrentWorkspace current,
                                     ICurrentUserService currentUser)
            : base(picker, permissions, current, currentUser)
        {
            _filters = filters;
        }

        // projectId = null shows all of the user's own filters
        public async Task<IActionResult> Index(int? projectId)
        {
            var vm = await BuildScopeAsync<SavedFilterIndexViewModel>(Permission, projectId);
            if (vm == null) return ToWorkspacePicker();

            // BuildScope picks the first project by default; here "no project" is a valid choice
            vm.ProjectId = projectId.HasValue && vm.Projects.Any(p => p.Id == projectId) ? projectId : null;
            vm.Filters = await _filters.GetVisibleAsync(UserId, vm.ProjectId);
            return View(vm);
        }
        [HttpGet]
        public async Task<IActionResult> Apply(int id)
        {
            var results = await _filters.ApplyAsync(UserId, id);

            ViewBag.FilterId = id;

            return View(results);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? projectId)
        {
            var vm = await BuildFormAsync(null, new SavedFilterInput { ProjectId = projectId });
            if (vm == null) return ToWorkspacePicker();
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Input")] SavedFilterInput input)
        {
            var result = await _filters.CreateAsync(UserId, input.ToDto());
            if (result.Succeeded)
            {
                TempData["Success"] = "Filter saved.";
                return RedirectToAction(nameof(Index), new { projectId = input.ProjectId });
            }

            AddError(result, "Input");
            var vm = await BuildFormAsync(null, input);
            if (vm == null) return ToWorkspacePicker();
            return View("Form", vm);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var mine = (await _filters.GetVisibleAsync(UserId, null)).FirstOrDefault(f => f.Id == id);
            if (mine == null)
            {
                TempData["Error"] = "Filter not found.";
                return RedirectToAction(nameof(Index));
            }

            var vm = await BuildFormAsync(id, SavedFilterInput.FromDto(mine));
            if (vm == null) return ToWorkspacePicker();
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Input")] SavedFilterInput input)
        {
            var result = await _filters.UpdateAsync(UserId, id, input.ToDto());
            if (result.Succeeded)
            {
                TempData["Success"] = "Filter updated.";
                return RedirectToAction(nameof(Index), new { projectId = input.ProjectId });
            }

            AddError(result, "Input");
            var vm = await BuildFormAsync(id, input);
            if (vm == null) return ToWorkspacePicker();
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int? projectId)
            => Done(await _filters.DeleteAsync(UserId, id), "Filter removed.", nameof(Index), new { projectId });

        private async Task<SavedFilterFormViewModel?> BuildFormAsync(int? filterId, SavedFilterInput input)
        {
            var scope = await BuildScopeAsync<SavedFilterIndexViewModel>(Permission, null);
            if (scope == null) return null;

            return new SavedFilterFormViewModel
            {
                FilterId = filterId,
                WorkspaceName = scope.WorkspaceName,
                Projects = scope.Projects,
                Input = input
            };
        }
    }
}
