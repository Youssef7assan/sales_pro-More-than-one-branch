using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Services;
using PesticideShop.Middleware;
using OfficeOpenXml;
using Microsoft.AspNetCore.Authentication.Cookies;

// EPPlus 8+ license is set in the controller

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
	options.UseSqlServer(connectionString));

// Add Activity Service
builder.Services.AddScoped<IActivityService, ActivityService>();

// Add Daily Inventory Service
builder.Services.AddScoped<IDailyInventoryService, DailyInventoryService>();

// Add Cashier Service
builder.Services.AddScoped<ICashierService, CashierService>();
builder.Services.AddHttpContextAccessor();

// Add Financial Service
builder.Services.AddScoped<FinancialService>();

// Add WhatsApp Service
builder.Services.AddScoped<IWhatsAppService, WhatsAppService>();

// Add Branch Service
builder.Services.AddScoped<IBranchService, BranchService>();

// Add Employee Service
builder.Services.AddScoped<IEmployeeService, EmployeeService>();

// Add Permission Service
builder.Services.AddScoped<IPermissionService, PermissionService>();

// Add Chat Service
builder.Services.AddScoped<IChatService, ChatService>();

// Add SignalR
builder.Services.AddSignalR();

// Add POS Service



builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
	options.SignIn.RequireConfirmedAccount = false;
	options.Password.RequireDigit = true;
	options.Password.RequireLowercase = true;
	options.Password.RequireNonAlphanumeric = true;
	options.Password.RequireUppercase = true;
	options.Password.RequiredLength = 8;
	options.Password.RequiredUniqueChars = 1;

	// Lockout settings
	options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
	options.Lockout.MaxFailedAccessAttempts = 5;
	options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

// Configure Session
builder.Services.AddSession(options =>
{
	options.IdleTimeout = TimeSpan.FromDays(30); // 30 days
	options.Cookie.HttpOnly = true;
	options.Cookie.IsEssential = true;
	options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// Configure Authentication Cookie
builder.Services.ConfigureApplicationCookie(options =>
{
	options.ExpireTimeSpan = TimeSpan.FromDays(30); // 30 days
	options.SlidingExpiration = true; // Extend expiration on activity
	options.Cookie.HttpOnly = true;
	options.Cookie.IsEssential = true;
	options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
	options.LoginPath = "/Identity/Account/Login";
	options.LogoutPath = "/Identity/Account/Logout";
	options.AccessDeniedPath = "/Error/AccessDenied";
});
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.UseMigrationsEndPoint();
}
//else
//{
//	app.UseExceptionHandler("/Error");
//	app.UseStatusCodePagesWithReExecute("/Error/{0}");
//	// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
//	app.UseHsts();
//}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Add Session middleware
app.UseSession();

// Add Remember Me middleware
app.Use(async (context, next) =>
{
    // Check if user is not authenticated but has Remember Me cookie
    if (!context.User.Identity.IsAuthenticated)
    {
        var rememberMeCookie = context.Request.Cookies["RememberMe"];
        if (!string.IsNullOrEmpty(rememberMeCookie))
        {
            // Log that Remember Me cookie was found
            var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogInformation($"Remember Me cookie found for user ID: {rememberMeCookie}");
        }
    }
    
    await next();
});

// Security headers
app.Use(async (context, next) =>
{
	context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
	context.Response.Headers.Add("X-Frame-Options", "DENY");
	context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
	context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
	await next();
});


//Custom error handling middleware
//app.Use(async (context, next) =>
//{
//    try
//    {
//        await next();
//    }
//    catch (Exception ex)
//    {
//        context.Response.StatusCode = 500;
//context.Response.Redirect("/Error");
//return;
//    }
//});

app.UseAuthentication();
app.UseAuthorization();

// Add custom error handling
app.UseStatusCodePagesWithReExecute("/Error/{0}");

// Add First Time Setup Middleware (before Branch Context)
app.UseFirstTimeSetup();

// Add Branch Context Middleware
app.UseBranchContext();

app.MapControllerRoute(
	name: "default",
	pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

// Map SignalR Hub
app.MapHub<PesticideShop.Hubs.ChatHub>("/chathub");

app.MapControllerRoute(
	name: "areas",
	pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.Run();
