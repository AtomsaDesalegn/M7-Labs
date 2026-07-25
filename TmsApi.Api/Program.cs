using Scalar.AspNetCore;
using TmsApi.Api;
using TmsApi.Api.Middleware;
using TmsApi.Application;
using TmsApi.Domain;
using TmsApi.Infrastructure;
using TmsApi.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// --- Logger and Host configuration ---
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

// =========================================================================
// 🧰 SERVICES REGISTRATION (Layered Clean Extension Methods)
// =========================================================================
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddPresentation(builder.Environment);

// =========================================================================
// 🚀 BUILD THE APPLICATION
// =========================================================================
var app = builder.Build();

// =========================================================================
// 🛣️ MIDDLEWARE PIPELINE
// =========================================================================
app.UseExceptionHandler();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference(options =>
    {
        options.WithTitle("TMS API Reference")
               .WithTheme(ScalarTheme.DeepSpace)
               .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient)
               .WithOpenApiRoutePattern("/openapi/{documentName}.json");
    });

    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<TmsDbContext>();
    await DataSeeder.SeedAsync(context);
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseRateLimiter();

// CORS
app.UseCors();

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<V1DeprecationMiddleware>();

app.MapControllers();

app.MapHealthChecks("/health/live").DisableRateLimiting();
app.MapHealthChecks("/health/ready").DisableRateLimiting();

app.Run();