using Scalar.AspNetCore;
using TmsApi.Api;
using TmsApi.Api.Middleware;
using TmsApi.Application;
using TmsApi.Infrastructure;
using TmsApi.Infrastructure.Persistence;
using TmsApi.Infrastructure.Transcripts;
using System.Threading.Channels;
using TmsApi.Infrastructure.Workers;
using TmsApi.Application.Transcripts;
using Asp.Versioning;
using TmsApi.Api.Hubs;
using TmsApi.Application.Notifications;
using TmsApi.Api.Notifications;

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

// 👈 2. ADD THIS API VERSIONING CONFIGURATION HERE
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(2, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    // THIS LINE TELLS ASP.NET TO READ VERSION FROM THE ROUTE (/v2/)
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
}).AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    policy.WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod());
});

builder.Services.AddSingleton<ITranscriptStatusStore, InMemoryTranscriptStatusStore>();

builder.Services.AddSingleton(Channel.CreateBounded<TranscriptRequest>(
    new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.Wait
    }));

builder.Services.AddHostedService<TranscriptWorker>();

builder.Services.AddSignalR();
builder.Services.AddSingleton<ITranscriptNotificationService, SignalRTranscriptNotificationService>();


builder.Services.AddSignalR().AddStackExchangeRedis(
builder.Configuration.GetConnectionString("Redis")!,
options => options.Configuration.ChannelPrefix = "tms-signalr");

// =========================================================================
// 🚀 BUILD THE APPLICATION
// =========================================================================
var app = builder.Build();

app.MapHub<TmsHub>("/hubs/tms");


app.UseCors("AllowAngular");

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