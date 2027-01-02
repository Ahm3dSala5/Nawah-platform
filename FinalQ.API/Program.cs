using FinalQ.API.Extensions;
using FinalQ.API.Filters;
using FinalQ.API.Middleware;
using FinalQ.Application;
using FinalQ.Infrastructure;
using FinalQ.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(o => o.Filters.Add<ValidationFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiSecurity(builder.Configuration);

var connectionString = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<FinalQContext>
    (options => options.UseSqlServer(connectionString));

var app = builder.Build();
await app.Services.InitializeDatabaseAsync(app.Configuration);

app.UseExceptionHandler();
app.UseHttpsRedirection();
// The web interface is served from wwwroot, so it shares the API's origin.
app.UseDefaultFiles();
// Browsers revalidate every file, so a new release never runs old scripts against a new page.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache"
});
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
// Unknown addresses get a friendly 404 page; unknown API routes stay empty.
app.MapFallback(async context =>
{
    context.Response.StatusCode = StatusCodes.Status404NotFound;
    if (context.Request.Path.StartsWithSegments("/api")) return;
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(Path.Combine(app.Environment.WebRootPath, "404.html"));
});

app.Run();
