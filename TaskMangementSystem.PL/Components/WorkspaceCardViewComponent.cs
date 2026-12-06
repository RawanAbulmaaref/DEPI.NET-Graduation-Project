using Microsoft.AspNetCore.Mvc;
using TaskMangementSystem.PL.Services;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Components
{
    public class WorkspaceCardViewComponent : ViewComponent
    {
        private readonly ICurrentWorkspace _current;

        public WorkspaceCardViewComponent(ICurrentWorkspace current)
        {
            _current = current;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var ws = await _current.GetAsync();
            if (ws == null)
                return View(new WorkspaceCardViewModel());

            return View(new WorkspaceCardViewModel
            {
                HasWorkspace = true,
                Name = ws.Name,
                RoleName = ws.RoleName,
                Initial = ws.Name.Substring(0, 1).ToUpperInvariant()
            });
        }
    }
}
