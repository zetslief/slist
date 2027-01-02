using Serv.Db;
using Serv.Methods;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using System.Diagnostics;
using Serv;
using System.Data.Common;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<SlistDb>(o => o.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddAntiforgery();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.ExpireTimeSpan = TimeSpan.FromDays(1);
    o.SlidingExpiration = true;
    o.AccessDeniedPath = "/login";
    o.LoginPath = "/login";
});
builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(
    new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddSingleton<ComponentProvider>();
builder.Services.AddHostedService<RequestTraceListener>();

var app = builder.Build();

app.UseCookiePolicy(new()
{
    MinimumSameSitePolicy = SameSiteMode.Strict,
});

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", PageMethods.GetRootPage).WithName("home").DisableAntiforgery().AllowCookieRedirect();
app.MapGet("/login", PageMethods.GetLoginPage).WithName("login").DisableAntiforgery()
    .AllowAnonymous();
app.MapGet("/lists/{listId}", PageMethods.GetListPageAsync).WithName("list").DisableAntiforgery();

app.MapPost("/register", AuthDataMethods.RegisterAsync).DisableAntiforgery()
    .AllowAnonymous();
app.MapPost("/login", AuthDataMethods.LoginAsync).DisableAntiforgery()
    .AllowAnonymous();
app.MapPost("/lists/new", ListDataMethods.CreateAsync);
app.MapPut("/lists/{listId}", ListDataMethods.RenameListAsync);
app.MapDelete("/lists/{listId}", ListDataMethods.DeleteListAsync);
app.MapPost("/items/new", ItemDataMethods.AppendItemAsync);
app.MapGet("/items/{itemId}", ItemDataMethods.GetItemAsync);
app.MapPost("/items/{itemId}/toggle", ItemDataMethods.ToggleItemAsync);
app.MapPut("/items/{itemId}", ItemDataMethods.UpdateItemAsync);
app.MapDelete("/items/{itemId}", ItemDataMethods.DeleteItemAsync);

app.Run();