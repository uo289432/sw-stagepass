using System.Threading.RateLimiting;

const string corsPolicyName = "StagePassCors";
const string rateLimitPolicyName = "fixed";

var builder = WebApplication.CreateBuilder(args);

// YARP Reverse Proxy
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// CORS Policy
builder.Services.AddCors(options =>
{
    options.AddPolicy(corsPolicyName, policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

// Per-IP Fixed Window Rate Limiting (configurable via RateLimiting:PermitLimit and RateLimiting:WindowSeconds)
var permitLimit = builder.Configuration.GetValue<int?>("RateLimiting:PermitLimit") ?? 60;
var windowSeconds = builder.Configuration.GetValue<int?>("RateLimiting:WindowSeconds") ?? 60;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(rateLimitPolicyName, httpContext =>
    {
        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: clientIp,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });
});

var app = builder.Build();

app.UseCors(corsPolicyName);
app.UseRateLimiter();

app.MapGet("/", () => "Hello World!");
app.MapGet("/health", () => Results.Ok(new { service = "WS.StagePass.ApiGateway", status = "ok" }));
app.MapReverseProxy().RequireRateLimiting(rateLimitPolicyName);

app.Run();
