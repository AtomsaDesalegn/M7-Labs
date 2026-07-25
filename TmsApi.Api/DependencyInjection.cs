using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TmsApi.Api.ExceptionHandlers;
using TmsApi.Api.RateLimiting;
using TmsApi.Infrastructure.Services;
namespace TmsApi.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        // 1. Core API Services
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.WithOrigins("http://localhost:4200")
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            });
        });

        services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
                options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
            });

        // 2. Sub-module Extensions
        services.AddApiVersioningAndOpenApi();
        services.AddCustomAuth(environment);
        services.AddCustomRateLimiting();
        services.AddHealthChecks();

        return services;
    }

    private static IServiceCollection AddApiVersioningAndOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi("v1", options => { options.ShouldInclude = description => description.GroupName == "v1"; });
        services.AddOpenApi("v2", options => { options.ShouldInclude = description => description.GroupName == "v2"; });

        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
            options.ApiVersionReader = ApiVersionReader.Combine(
                new UrlSegmentApiVersionReader(),
                new HeaderApiVersionReader("X-Api-Version")
            );
        })
        .AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

        return services;
    }

    private static IServiceCollection AddCustomAuth(this IServiceCollection services, IWebHostEnvironment environment)
    {
        services.AddAuthentication("Training")
            .AddScheme<AuthenticationSchemeOptions, TrainingAuthHandler>("Training", null);

        services.AddAuthorization(options =>
        {
            if (environment.IsDevelopment())
            {
                options.DefaultPolicy = new AuthorizationPolicyBuilder().RequireAssertion(_ => true).Build();
            }
            else
            {
                options.DefaultPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            }
        });

        return services;
    }

    private static IServiceCollection AddCustomRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            // 1. Global Limiter (Partitioned by ApiKeyTier)
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                var (partitionKey, tier) = ApiKeyResolver.Resolve(httpContext);
                return tier switch
                {
                    ApiKeyTier.Paid => RateLimitPartition.GetTokenBucketLimiter(
                        partitionKey: $"paid:{partitionKey}",
                        factory: _ => new TokenBucketRateLimiterOptions
                        {
                            TokenLimit = 200,
                            TokensPerPeriod = 100,
                            ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }),
                    ApiKeyTier.Free => RateLimitPartition.GetTokenBucketLimiter(
                        partitionKey: $"free:{partitionKey}",
                        factory: _ => new TokenBucketRateLimiterOptions
                        {
                            TokenLimit = 30,
                            TokensPerPeriod = 10,
                            ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }),
                    _ => RateLimitPartition.GetTokenBucketLimiter(
                        partitionKey: $"anot:{partitionKey}",
                        factory: _ => new TokenBucketRateLimiterOptions
                        {
                            TokenLimit = 10,
                            TokensPerPeriod = 5,
                            ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        })
                };
            });

            // 2. Named Policies
            options.AddConcurrencyLimiter("transcripts", opt =>
            {
                opt.PermitLimit = 5;
                opt.QueueLimit = 20;
                opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            });

            options.AddTokenBucketLimiter("search", opt =>
            {
                opt.TokenLimit = 10;
                opt.TokensPerPeriod = 5;
                opt.ReplenishmentPeriod = TimeSpan.FromSeconds(10);
                opt.QueueLimit = 2;
            });

            // 3. Rejection & Error Response Settings
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, ct) =>
            {
                var retryAfter = "10";
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var ts))
                    retryAfter = ((int)ts.TotalSeconds).ToString();

                context.HttpContext.Response.Headers.RetryAfter = retryAfter;
                context.HttpContext.Response.ContentType = "application/problem+json";

                await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Title = "Rate limit exceeded",
                    Detail = $"Too many requests. Retry after {retryAfter} seconds.",
                    Status = StatusCodes.Status429TooManyRequests,
                    Type = "https://tms.local/errors/rate_limit_exceeded"
                }, ct);
            };
        });

        return services;
    }
}