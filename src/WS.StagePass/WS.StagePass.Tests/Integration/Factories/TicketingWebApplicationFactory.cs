using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Ticketing;
using WS.StagePass.Ticketing.Data;
using WS.StagePass.Ticketing.Messaging.Consumers;
using WS.StagePass.Ticketing.Model;

namespace WS.StagePass.Tests.Integration.Factories;

public class TicketingWebApplicationFactory : WebApplicationFactory<TicketingApiMarker>
{
    public static readonly Guid FanUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    public static readonly Guid PromoterUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2");
    public static readonly Guid AdminUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3");

    public static readonly Guid SeedConcertId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SeedStandingZoneId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
    public static readonly Guid SeedLimitedVipZoneId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");

    public const string DemoPassword = "Password123!";
    public const string FanEmail = "fan@stagepass.com";
    public const string PromoterEmail = "promoter@stagepass.com";
    public const string AdminEmail = "admin@stagepass.com";

    private readonly string _databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("Jwt:SecretKey", TestHelpers.TestJwtSecretKey);
        builder.UseSetting("Jwt:Issuer", TestHelpers.TestJwtIssuer);
        builder.UseSetting("Jwt:Audience", TestHelpers.TestJwtAudience);
        builder.UseSetting("Jwt:ExpirationMinutes", "60");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<TicketingDbContext>>();
            services.RemoveAll<TicketingDbContext>();

            services.AddDbContext<TicketingDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.AddMassTransitTestHarness(bus =>
            {
                bus.AddConsumer<ConcertPublishedConsumer>();
            });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TicketingDbContext>();
        SeedDatabase(dbContext);

        return host;
    }

    private static void SeedDatabase(TicketingDbContext context)
    {
        context.Database.EnsureCreated();

        if (!context.Users.Any())
        {
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword);
            var now = DateTime.UtcNow;

            context.Users.AddRange(
                new User
                {
                    Id = FanUserId,
                    Email = FanEmail,
                    FullName = "StagePass Fan",
                    PasswordHash = passwordHash,
                    Role = "Fan",
                    CreatedAtUtc = now
                },
                new User
                {
                    Id = PromoterUserId,
                    Email = PromoterEmail,
                    FullName = "StagePass Promoter",
                    PasswordHash = passwordHash,
                    Role = "Promoter",
                    CreatedAtUtc = now
                },
                new User
                {
                    Id = AdminUserId,
                    Email = AdminEmail,
                    FullName = "StagePass Admin",
                    PasswordHash = passwordHash,
                    Role = "Admin",
                    CreatedAtUtc = now
                });
        }

        if (!context.TicketZones.Any())
        {
            context.TicketZones.AddRange(
                new TicketZone
                {
                    Id = SeedStandingZoneId,
                    ConcertId = SeedConcertId,
                    Name = "Standing",
                    Price = 45.00m,
                    TotalSeats = 50,
                    AvailableSeats = 50
                },
                new TicketZone
                {
                    Id = SeedLimitedVipZoneId,
                    ConcertId = SeedConcertId,
                    Name = "VIP",
                    Price = 150.00m,
                    TotalSeats = 2,
                    AvailableSeats = 2
                });
        }

        context.SaveChanges();
    }
}

