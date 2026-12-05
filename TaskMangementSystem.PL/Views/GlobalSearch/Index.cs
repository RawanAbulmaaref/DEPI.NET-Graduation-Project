
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.Domain.Entities;

@model IReadOnlyList<TaskManagementSystem.BLL.DTOs.GlobalSearchDto>

@{
    ViewData["Title"] = "Search Results";
ViewData["Section"] = "Search";
var keyword = ViewBag.Keyword as string;
}

< div class= "container-fluid py-4" >
    < div class= "mb-4" >
        < h2 class= "fw-bold" > Search Results </ h2 >
        < p class= "text-muted" >
            @if(!string.IsNullOrWhiteSpace(keyword))
            {
                < span > Results for "<strong>@keyword</strong>" </ span >
            }
            else
{
                < span > Search for tasks in your current workspace.</ span >
            }
        </ p >
    </ div >

    < form asp - controller = "GlobalSearch"
          asp - action = "Index"
          method = "get"
          class= "mb-4" >
        < div class= "input-group" >
            < input type = "search"
                   name = "keyword"
                   value = "@keyword"
                   class= "form-control"
                   placeholder = "Search tasks, descriptions, boards or projects..."
                   autocomplete = "off" />

            < button type = "submit" class= "btn btn-primary" >
                < i class= "bi bi-search" ></ i > Search
            </ button >
        </ div >
    </ form >

    @if(string.IsNullOrWhiteSpace(keyword))
    {
        < div class= "text-center py-5" >
            < i class= "bi bi-search fs-1 text-muted" ></ i >
            < h5 class= "mt-3" > Start searching </ h5 >
            < p class= "text-muted" > Enter a keyword to find matching tasks.</p>
        </div>
    }
    else if (Model.Count == 0)
{
        < div class= "text-center py-5" >
            < i class= "bi bi-inbox fs-1 text-muted" ></ i >
            < h5 class= "mt-3" > No results found</h5>
            <p class= "text-muted" >
                Try another keyword or check your spelling.
            </p>
        </div>
    }
    else
{
        < div class= "d-flex justify-content-between align-items-center mb-3" >
            < span class= "text-muted" >
                @Model.Count result(s) found
            </ span >
        </ div >

        < div class= "row g-3" >
            @foreach(var task in Model)
            {
                < div class= "col-12" >
                    < div class= "card shadow-sm" >
                        < div class= "card-body" >
                            < div class= "d-flex justify-content-between gap-3" >
                                < div >
                                    < h5 class= "mb-2" > @task.Title </ h5 >

                                    @if(!string.IsNullOrWhiteSpace(task.Description))
                                    {
                                        < p class= "text-muted mb-3" >
                                            @task.Description
                                        </ p >
                                    }

                                    < div class= "small text-muted" >
                                        < span >
                                            < i class= "bi bi-folder" ></ i >
                                            @task.ProjectName
                                        </ span >

                                        < span class= "mx-2" >·</ span >

                                        < span >
                                            < i class= "bi bi-kanban" ></ i >
                                            @task.BoardName
                                        </ span >

                                        < span class= "mx-2" >·</ span >

                                        < span >
                                            < i class= "bi bi-columns-gap" ></ i >
                                            @task.ColumnName
                                        </ span >
                                    </ div >
                                </ div >

                                < div class= "text-end" >
                                    < span class= "badge bg-secondary" >
                                        @task.Priority
                                    </ span >

                                    @if(task.DueDate.HasValue)
                                    {
                                        < div class= "small text-muted mt-2" >
                                            Due:
                                            @task.DueDate.Value.ToString("dd MMM yyyy")
                                        </ div >
                                    }
                                </ div >
                            </ div >
                        </ div >
                    </ div >
                </ div >
            }
        </ div >
    }
</ div >
