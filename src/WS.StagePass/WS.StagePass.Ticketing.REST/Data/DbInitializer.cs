using Microsoft.EntityFrameworkCore;
using WS.StagePass.Ticketing.Model;

namespace WS.StagePass.Ticketing.Data;

public static class DbInitializer
{
    // Concert ids must match the ones seeded by the Catalog service.
    public static readonly Guid Concert1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid Concert2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private const string SeedPassword = "Password123!";

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TicketingDbContext>();

        await context.Database.MigrateAsync();

        if (!await context.Users.AnyAsync())
        {
            SeedUsers(context);
            await context.SaveChangesAsync();
        }

        if (!await context.TicketZones.AnyAsync())
        {
            SeedTicketZones(context);
            await context.SaveChangesAsync();
        }
    }

    private static void SeedUsers(TicketingDbContext context)
    {
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(SeedPassword);
        var now = DateTime.UtcNow;

        var fan = CreateUser("fan@stagepass.com", "StagePass Fan", "Fan", passwordHash, now);
        var promoter = CreateUser("promoter@stagepass.com", "StagePass Promoter", "Promoter", passwordHash, now);
        var admin = CreateUser("admin@stagepass.com", "StagePass Admin", "Admin", passwordHash, now);

        context.Users.AddRange(fan, promoter, admin);
    }

    private static void SeedTicketZones(TicketingDbContext context)
    {
        var concert1Standing = CreateZone(Concert1Id, "Standing", 45.00m, 200);
        var concert1Stand = CreateZone(Concert1Id, "Stand", 65.00m, 100);
        var concert1Vip = CreateZone(Concert1Id, "VIP", 150.00m, 2);
        var concert2Standing = CreateZone(Concert2Id, "Standing", 50.00m, 250);
        var concert2Stand = CreateZone(Concert2Id, "Stand", 75.00m, 120);
        var concert2Vip = CreateZone(Concert2Id, "VIP", 180.00m, 20);

        context.TicketZones.AddRange(
            concert1Standing, concert1Stand, concert1Vip,
            concert2Standing, concert2Stand, concert2Vip);
    }
    private static User CreateUser(string email, string fullName, string role, string passwordHash, DateTime createdAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        Email = email,
        FullName = fullName,
        PasswordHash = passwordHash,
        Role = role,
        CreatedAtUtc = createdAtUtc
    };

    private static TicketZone CreateZone(Guid concertId, string name, decimal price, int totalSeats) => new()
    {
        Id = Guid.NewGuid(),
        ConcertId = concertId,
        Name = name,
        Price = price,
        TotalSeats = totalSeats,
        AvailableSeats = totalSeats
    };
}