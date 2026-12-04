
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;
using TaskManagementSystem.DAL.Repositories;
using TaskMangementSystem.PL.Authorization;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews(options =>
            {
                // Secure by default: all pages require authentication
                options.Filters.Add(new AuthorizeFilter());
            });

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

            // Check the user's security stamp on every request.
            // This helps apply security changes without waiting for 30 minutes.
            builder.Services.Configure<SecurityStampValidatorOptions>(options =>
            {
                options.ValidationInterval = TimeSpan.Zero;
            });

            // Cookie paths
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
            });

            // Data Access registrations
            builder.Services.AddScoped(
                typeof(IGenericRepository<>),
                typeof(GenericRepository<>));

            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<ICurrentWorkspace, CurrentWorkspace>();
            builder.Services.AddScoped<IEmailService, LoggingEmailService>();

            builder.Services.AddDataAccessRepositories();

            // Business layer + current user + permission policies
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddBusinessServices();
            builder.Services.AddPermissionPolicies();

            var app = builder.Build();

            // Seed roles, permissions and project templates
            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                // Apply pending database migrations
                context.Database.Migrate();

                // Seed roles, permissions and project templates
                DbSeeder.SeedAsync(context).GetAwaiter().GetResult();

                // Create the System Admin account
                IdentitySeeder.SeedSystemAdminAsync(
                    scope.ServiceProvider,
                    builder.Configuration["SystemAdmin:Email"]
                ).GetAwaiter().GetResult();
            }

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            // Authentication & Authorization
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
