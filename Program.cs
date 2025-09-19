using EmailService = Microsoft.AspNetCore.Identity.UI.Services.IEmailSender;
using TourismManagementSystem.Services;
using TourismManagementSystem.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TourismManagementSystem.Models;
using TourismManagementSystem.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddTransient<EmailService, EmailSender>();

// ***************************************************************
// CRITICAL: Ensure Session and HttpContextAccessor are fully added
// ***************************************************************
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Set a reasonable timeout
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true; // Essential for GDPR compliance and TempData
});
builder.Services.AddHttpContextAccessor();
// ***************************************************************

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// ***************************************************************
// CRITICAL: app.UseRouting() must be before app.UseSession() and app.UseAuthorization()
// app.UseSession() must be before UseEndpoints (MapControllerRoute/MapRazorPages)
// ***************************************************************
app.UseRouting();
app.UseSession(); // <-- THIS IS CRITICAL AND IN THE CORRECT ORDER
app.UseAuthorization();
app.MapRazorPages(); // Maps the Identity UI Razor Pages
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
// ***************************************************************


// Create a scope to get services (UserManager, RoleManager)
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    string[] roleNames = { Roles.Administrator, Roles.TravelAgent, Roles.Tourist };

    foreach (var roleName in roleNames)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }
}
app.Run();