using System.Net.Http.Headers;
using System.Text;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Polly;
using WS.StagePass.Catalog.Configuration;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.GraphQL;
using WS.StagePass.Catalog.GraphQL.Types;
using WS.StagePass.Catalog.Messaging.Consumers;
using WS.StagePass.Catalog.Services;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsEnvironment("Testing"))
{
    // Database
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

    builder.Services.AddPooledDbContextFactory<CatalogDbContext>(options =>
        options.UseNpgsql(connectionString));
}

// JWT Authentication & Authorization
var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
builder.Services.Configure<JwtSettings>(jwtSection);
var jwtSettings = jwtSection.Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT configuration section 'Jwt' is missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey)
    || string.IsNullOrWhiteSpace(jwtSettings.Issuer)
    || string.IsNullOrWhiteSpace(jwtSettings.Audience))
{
    throw new InvalidOperationException("JWT settings (SecretKey, Issuer, Audience) must be configured.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
            RoleClaimType = "role",
            NameClaimType = "name",
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// External Metadata (Deezer) & Caching
builder.Services.AddMemoryCache();

builder.Services
    .AddHttpClient<IMusicMetadataService, DeezerMusicMetadataService>(client =>
    {
        client.BaseAddress = new Uri("https://api.deezer.com/");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    })
    .AddStandardResilienceHandler(options =>
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
        options.Retry.MaxRetryAttempts = 2;
        options.Retry.BackoffType = DelayBackoffType.Exponential;
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);
    });

if (!builder.Environment.IsEnvironment("Testing"))
{
    // Messaging
    builder.Services.AddMassTransit(bus =>
    {
        bus.AddConsumer<TicketsReservedConsumer>();
        bus.AddConsumer<TicketsCancelledConsumer>();
        bus.AddConsumer<TicketZoneCreatedConsumer>();

        bus.UsingRabbitMq((context, cfg) =>
        {
            var rabbitMqHost = builder.Configuration["RabbitMq:Host"] ?? "localhost";
            var rabbitMqUsername = builder.Configuration["RabbitMq:Username"] ?? "guest";
            var rabbitMqPassword = builder.Configuration["RabbitMq:Password"] ?? "guest";

            cfg.Host(rabbitMqHost, h =>
            {
                h.Username(rabbitMqUsername);
                h.Password(rabbitMqPassword);
            });

            cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(2)));
            cfg.ConfigureEndpoints(context);
        });
    });
}

// HotChocolate GraphQL
builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>()
    .AddMutationType<Mutation>()
    .AddTypeExtension<ArtistExtensions>()
    .AddAuthorization()
    .AddProjections()
    .AddFiltering()
    .AddSorting()
    .AddMaxExecutionDepthRule(6)
    .RegisterDbContextFactory<CatalogDbContext>();

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing"))
{
    await CatalogDbInitializer.InitializeAsync(app.Services);
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "Hello World!");
app.MapGet("/health", () => Results.Ok(new { service = "WS.StagePass.Catalog", status = "ok" }));
app.MapGraphQL("/graphql");

app.Run();
