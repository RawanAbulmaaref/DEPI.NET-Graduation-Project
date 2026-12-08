
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;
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

                // The account works only after the owner of the email confirms it
                options.SignIn.RequireConfirmedEmail = true;
            })
 .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

            // Security stamp validation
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

            builder.Services.AddDataAccessRepositories();

            // Workspace and email services
            builder.Services.AddScoped<ICurrentWorkspace, CurrentWorkspace>();
            // Real SMTP when Smtp:Host is configured (user-secrets / environment variables),
            // otherwise the development stand-in that prints the email to the console
            builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("Smtp"));
            if (!string.IsNullOrWhiteSpace(builder.Configuration["Smtp:Host"]))
                builder.Services.AddScoped<IEmailService, SmtpEmailService>();
            else
                builder.Services.AddScoped<IEmailService, LoggingEmailService>();

            // Business layer + current user + permission policies
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddBusinessServices();

            // Background job: runs the due-date automation rules every few minutes
            builder.Services.AddHostedService<AutomationRuleWorker>();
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

                // Sample workspace, project, board, tasks, sprints, time entries and automation
                DemoDataSeeder.SeedAsync(context).GetAwaiter().GetResult();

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
                pattern: "{controller=Landing}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
