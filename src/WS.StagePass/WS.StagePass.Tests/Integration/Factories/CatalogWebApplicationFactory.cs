using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WS.StagePass.Catalog;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.Messaging.Consumers;
using WS.StagePass.Catalog.Model;
using WS.StagePass.Catalog.Services;
using WS.StagePass.Catalog.Services.Models;
using WS.StagePass.Tests.Helpers;

namespace WS.StagePass.Tests.Integration.Factories;

public class CatalogWebApplicationFactory : WebApplicationFactory<CatalogApiMarker>
{
    public static readonly Guid Promoter1Id = Guid.Parse("33333333-3333-3333-3333-333333333331");
    public static readonly Guid Promoter2Id = Guid.Parse("33333333-3333-3333-3333-333333333332");

    public static readonly Guid Artist1Id = Guid.Parse("44444444-4444-4444-4444-444444444441");
    public static readonly Guid Artist2Id = Guid.Parse("44444444-4444-4444-4444-444444444442");

    public static readonly Guid Venue1Id = Guid.Parse("55555555-5555-5555-5555-555555555551");
    public static readonly Guid Venue2Id = Guid.Parse("55555555-5555-5555-5555-555555555552");

    public static readonly Guid Concert1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid Concert2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly string _databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("Jwt:SecretKey", TestHelpers.TestJwtSecretKey);
        builder.UseSetting("Jwt:Issuer", TestHelpers.TestJwtIssuer);
        builder.UseSetting("Jwt:Audience", TestHelpers.TestJwtAudience);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextFactory<CatalogDbContext>>();
            services.RemoveAll<DbContextOptions<CatalogDbContext>>();
            services.RemoveAll<CatalogDbContext>();

            services.AddPooledDbContextFactory<CatalogDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.AddMassTransitTestHarness(bus =>
            {
                bus.AddConsumer<TicketsReservedConsumer>();
                bus.AddConsumer<TicketsCancelledConsumer>();
                bus.AddConsumer<TicketZoneCreatedConsumer>();
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMusicMetadataService>();
            services.AddSingleton<IMusicMetadataService, StubMusicMetadataService>();
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogDbContext>>();
        using var dbContext = factory.CreateDbContext();
        SeedDatabase(dbContext);

        return host;
    }

    private static void SeedDatabase(CatalogDbContext context)
    {
        context.Database.EnsureCreated();

        if (context.Artists.Any())
        {
            return;
        }

        var now = DateTime.UtcNow;

        var artist1 = new Artist
        {
            Id = Artist1Id,
            Name = "Vetusta Morla",
            Genre = "Indie Rock",
            Country = "Spain",
            Bio = "Spanish indie rock band from Madrid.",
            ImageUrl = "https://cdn.stagepass.test/artists/vetusta-morla.jpg"
        };

        var artist2 = new Artist
        {
            Id = Artist2Id,
            Name = "Rosalía",
            Genre = "Flamenco Pop",
            Country = "Spain",
            Bio = "Catalan singer and songwriter.",
            ImageUrl = "https://cdn.stagepass.test/artists/rosalia.jpg"
        };

        var venue1 = new Venue
        {
            Id = Venue1Id,
            Name = "Movistar Arena",
            City = "Madrid",
            Address = "Av. Felipe II, s/n, 28009 Madrid",
            Capacity = 17453
        };

        var venue2 = new Venue
        {
            Id = Venue2Id,
            Name = "Palau Sant Jordi",
            City = "Barcelona",
            Address = "Passeig Olímpic, 5-7, 08038 Barcelona",
            Capacity = 17960
        };

        var concert1 = new Concert
        {
            Id = Concert1Id,
            Title = "Vetusta Morla - 2026 Tour",
            Description = "Live at Movistar Arena.",
            DateUtc = now.Date.AddDays(10).AddHours(20),
            Status = ConcertStatus.Published,
            TotalSeatsSummary = 500,
            AvailableSeatsSummary = 320,
            PromoterId = Promoter1Id,
            ArtistId = Artist1Id,
            VenueId = Venue1Id,
            CreatedAtUtc = now
        };

        var concert2 = new Concert
        {
            Id = Concert2Id,
            Title = "Rosalía - World Tour",
            Description = "Live at Palau Sant Jordi.",
            DateUtc = now.Date.AddDays(20).AddHours(20),
            Status = ConcertStatus.Published,
            TotalSeatsSummary = 400,
            AvailableSeatsSummary = 400,
            PromoterId = Promoter2Id,
            ArtistId = Artist2Id,
            VenueId = Venue2Id,
            CreatedAtUtc = now
        };

        context.Artists.AddRange(artist1, artist2);
        context.Venues.AddRange(venue1, venue2);
        context.Concerts.AddRange(concert1, concert2);
        context.SaveChanges();
    }

    private sealed class StubMusicMetadataService : IMusicMetadataService
    {
        public Task<ArtistExternalInfoDto> GetArtistInfoAsync(string artistName, CancellationToken ct = default) =>
            Task.FromResult(new ArtistExternalInfoDto
            {
                DeezerId = 1001,
                PictureUrl = BuildPictureUrl(artistName),
                FansCount = 10000,
                DeezerUrl = $"https://www.deezer.com/artist/1001",
                TopAlbums = [new ArtistAlbumDto("Stub Album", "2025-01-01", "https://cdn.stagepass.test/album.jpg")],
                TopTracks = [new ArtistTrackDto("Stub Track", 210, "https://cdn.stagepass.test/preview.mp3")],
                Source = ArtistMetadataSource.Deezer
            });

        public Task<string?> GetArtistPictureUrlAsync(string artistName, CancellationToken ct = default) =>
            Task.FromResult<string?>(BuildPictureUrl(artistName));

        private static string BuildPictureUrl(string artistName) =>
            $"https://cdn.stagepass.test/artists/{Uri.EscapeDataString(artistName.Trim().ToLowerInvariant())}.jpg";
    }
}

