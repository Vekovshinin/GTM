using System.Security.Claims;
using GTM.Data;
using GTM.Models;
using GTM.Options;
using GTM.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AnalysisOptions>(builder.Configuration.GetSection(AnalysisOptions.SectionName));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IRetrospectiveAnalysisService, RetrospectiveAnalysisService>();
builder.Services.AddScoped<IPlastHistoryService, PlastHistoryService>();
builder.Services.AddScoped<ModelImportService>();
builder.Services.AddScoped<ReportExportService>();
builder.Services.AddScoped<IPvtService, PvtService>();
builder.Services.AddScoped<IGtmEffectService, GtmEffectService>();
builder.Services.AddScoped<IDataQualityService, DataQualityService>();
builder.Services.AddScoped<IGtmCandidateService, GtmCandidateService>();
builder.Services.AddScoped<IInjectionAnalyticsService, InjectionAnalyticsService>();
builder.Services.AddScoped<FieldReportBuilder>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/account/login";
        options.LogoutPath = "/account/logout";
        options.AccessDeniedPath = "/account/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy("CanEdit", policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.Engineer));
    options.AddPolicy("CanEditGeology", policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.Engineer, AppRoles.Geologist));
    options.AddPolicy("CanManageStatus", policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.Engineer, AppRoles.Manager));
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AllowAnonymousToPage("/Account/Login");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AllowAnonymousToPage("/Privacy");
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        db.Database.Migrate();
        await AuthSeed.EnsureAsync(db);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Не удалось применить миграции или seed. Проверьте PostgreSQL и строку подключения (env ConnectionStrings__DefaultConnection).");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();

public partial class Program { }
