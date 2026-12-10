using Microsoft.EntityFrameworkCore;
using WS.StagePass.Ticketing.Model;

namespace WS.StagePass.Ticketing.Data;

public static class DbInitializer
{
    public static readonly Guid Concert1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid Concert2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TicketingDbContext>();

        await context.Database.MigrateAsync();

        if (!await context.Users.AnyAsync())
        {
            var passwordHash = BCrypt.Net.BCrypt.HashPassword("Password123!");
            var now = DateTime.UtcNow;

            context.Users.AddRange(
                new User
                {
                    Id = Guid.NewGuid(),
                    Email = "fan@stagepass.com",
                    FullName = "StagePass Fan",
                    PasswordHash = passwordHash,
                    Role = "Fan",
                    CreatedAtUtc = now
                },
                new User
                {
                    Id = Guid.NewGuid(),
                    Email = "promoter@stagepass.com",
                    FullName = "StagePass Promoter",
                    PasswordHash = passwordHash,
                    Role = "Promoter",
                    CreatedAtUtc = now
                },
                new User
                {
                    Id = Guid.NewGuid(),
                    Email = "admin@stagepass.com",
                    FullName = "StagePass Admin",
                    PasswordHash = passwordHash,
                    Role = "Admin",
                    CreatedAtUtc = now
                }
            );

            await context.SaveChangesAsync();
        }

        if (!await context.TicketZones.AnyAsync())
        {
            context.TicketZones.AddRange(
                // Concert 1
                new TicketZone
                {
                    Id = Guid.NewGuid(),
                    ConcertId = Concert1Id,
                    Name = "Pista",
                    Price = 45.00m,
                    TotalSeats = 200,
                    AvailableSeats = 200
                },
                new TicketZone
                {
                    Id = Guid.NewGuid(),
                    ConcertId = Concert1Id,
                    Name = "Grada",
                    Price = 65.00m,
                    TotalSeats = 100,
                    AvailableSeats = 100
                },
                new TicketZone
                {
                    Id = Guid.NewGuid(),
                    ConcertId = Concert1Id,
                    Name = "VIP",
                    Price = 150.00m,
                    TotalSeats = 2,
                    AvailableSeats = 2
                },
                // Concert 2
                new TicketZone
                {
                    Id = Guid.NewGuid(),
                    ConcertId = Concert2Id,
                    Name = "Pista",
                    Price = 50.00m,
                    TotalSeats = 250,
                    AvailableSeats = 250
                },
                new TicketZone
                {
                    Id = Guid.NewGuid(),
                    ConcertId = Concert2Id,
                    Name = "Grada",
                    Price = 75.00m,
                    TotalSeats = 120,
                    AvailableSeats = 120
                },
                new TicketZone
                {
                    Id = Guid.NewGuid(),
                    ConcertId = Concert2Id,
                    Name = "VIP",
                    Price = 180.00m,
                    TotalSeats = 20,
                    AvailableSeats = 20
                }
            );

            await context.SaveChangesAsync();
        }
    }
}

