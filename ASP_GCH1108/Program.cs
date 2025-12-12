using ASP_GCH1108.Data;
using ASP_GCH1108.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString, sqliteOptions => 
    {
        sqliteOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
    }));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Apply migrations automatically in development
if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        try
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            // Delete database if it exists to ensure fresh schema (for development only)
            if (context.Database.CanConnect())
            {
                context.Database.EnsureDeleted();
            }
            // Create database with current schema
            context.Database.EnsureCreated();
            
            // Enable foreign keys for SQLite
            context.Database.ExecuteSqlRaw("PRAGMA foreign_keys = ON;");
            
            // Seed admin user and role
            var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            
            // Create all roles if they don't exist
            string[] roles = { "Admin", "Employer", "JobSeeker" };
            foreach (var roleName in roles)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
            
            // Create admin user if it doesn't exist
            const string adminEmail = "admin@example.com";
            const string adminPassword = "Admin@123";
            
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true // Confirm email so user can log in
                };
                
                var result = await userManager.CreateAsync(adminUser, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    logger.LogInformation("Admin user created successfully. Email: {Email}", adminEmail);
                }
            }
            
            // Create sample employer user for sample jobs
            const string employerEmail = "employer@example.com";
            const string employerPassword = "Employer@123";
            var employerUser = await userManager.FindByEmailAsync(employerEmail);
            if (employerUser == null)
            {
                employerUser = new IdentityUser
                {
                    UserName = employerEmail,
                    Email = employerEmail,
                    EmailConfirmed = true
                };
                var employerResult = await userManager.CreateAsync(employerUser, employerPassword);
                if (employerResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(employerUser, "Employer");
                }
            }
            
            // Create 2 sample pending jobs (only if they don't exist)
            var existingSampleJobs = await context.JobList
                .Where(j => j.JobTitle == "Senior Software Developer" || j.JobTitle == "Marketing Manager")
                .ToListAsync();
            
            if (existingSampleJobs.Count == 0 && employerUser != null)
            {
                var sampleJobs = new List<JobList>
                {
                    new JobList
                    {
                        JobTitle = "Senior Software Developer",
                        JobDescription = "We are looking for an experienced software developer to join our team. You will be responsible for developing and maintaining web applications using ASP.NET Core and modern web technologies.",
                        RequiredProfiles = "Bachelor's degree in Computer Science, 5+ years of experience in C# and ASP.NET Core, Knowledge of SQL Server, Experience with Git",
                        ApplicationDeadline = DateTime.Now.AddDays(30),
                        Category = "IT",
                        status = false, // Pending approval
                        UserId = employerUser.Id,
                        UserName = employerEmail
                    },
                    new JobList
                    {
                        JobTitle = "Marketing Manager",
                        JobDescription = "Seeking a creative and strategic Marketing Manager to lead our marketing campaigns. You will develop marketing strategies, manage social media presence, and coordinate with external agencies.",
                        RequiredProfiles = "Bachelor's degree in Marketing or related field, 3+ years of marketing experience, Strong communication skills, Experience with digital marketing tools",
                        ApplicationDeadline = DateTime.Now.AddDays(45),
                        Category = "Marketing",
                        status = false, // Pending approval
                        UserId = employerUser.Id,
                        UserName = employerEmail
                    }
                };
                
                context.JobList.AddRange(sampleJobs);
                await context.SaveChangesAsync();
                var logger = services.GetRequiredService<ILogger<Program>>();
                logger.LogInformation("Sample jobs created successfully.");
            }
        }
        catch (Exception ex)
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "An error occurred while migrating the database.");
        }
    }
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();
