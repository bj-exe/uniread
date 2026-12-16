using Microsoft.AspNetCore.Authentication.Cookies;
using UniRead.Data;
using UniRead.Security;

var builder = WebApplication.CreateBuilder(args);
PdfSharp.Fonts.GlobalFontSettings.UseWindowsFontsUnderWindows = true;

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Signs out suspended accounts and supplies the unread-message badge.
    options.Filters.Add(new ActiveAccountAttribute());
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = ".UniReadAuth";
        options.Cookie.HttpOnly = true;
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/";   // signed-in students who open an admin page land on Home
        options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
        options.SlidingExpiration = true;
    });

string connectionString = builder.Configuration.GetConnectionString("UniReadDb");
Database.ConnectionString = connectionString;

var app = builder.Build();

// The optional local admin seed stays out of source control and published builds.
DatabaseSetup.Run(Path.Combine(app.Environment.ContentRootPath, "Database", "UniReadDb.sql"), connectionString);
if (app.Environment.IsDevelopment())
{
    DatabaseSetup.Run(Path.Combine(app.Environment.ContentRootPath, "Database", "Admin.local.sql"), connectionString);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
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

app.MapControllerRoute("Login", "Login", new { controller = "Account", action = "Login" });
app.MapControllerRoute("Register", "Register", new { controller = "Account", action = "Register" });
app.MapControllerRoute("VerifyEmail", "VerifyEmail", new { controller = "Account", action = "VerifyEmail" });
app.MapControllerRoute("MyAccount", "Account", new { controller = "Account", action = "Manage" });
app.MapControllerRoute("ListingDetails", "Listing/{id}",
    new { controller = "Listing", action = "Details" },
    new { id = @"\d+" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
