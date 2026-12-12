using Microsoft.EntityFrameworkCore;
using WS.StagePass.Catalog.Model;
using WS.StagePass.Catalog.Services;

namespace WS.StagePass.Catalog.Data;

public static class CatalogDbInitializer
{
    // Concert ids must match the ConcertId values seeded by the Ticketing service.
    public static readonly Guid Concert1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid Concert2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid SeedPromoterId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    // Sum of the seeded ticket zones (Standing + Stand + VIP) in Ticketing.
    private const int Concert1AvailableSeats = 302;
    private const int Concert2AvailableSeats = 390;

    private const int ConcertStartHourUtc = 20;

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogDbContext>>();
        await using var context = await factory.CreateDbContextAsync();

        await context.Database.MigrateAsync();

        if (!await context.Artists.AnyAsync())
        {
            await SeedAsync(context);
        }

        await BackfillTotalSeatsSummaryAsync(context);

        var musicMetadataService = scope.ServiceProvider.GetRequiredService<IMusicMetadataService>();
        await BackfillMissingArtistImagesAsync(context, musicMetadataService);
    }

    private static async Task BackfillTotalSeatsSummaryAsync(CatalogDbContext context)
    {
        var concerts = await context.Concerts
            .Where(c => c.TotalSeatsSummary == 0)
            .ToListAsync();

        if (concerts.Count == 0)
        {
            return;
        }

        foreach (var concert in concerts)
        {
            concert.TotalSeatsSummary = concert.AvailableSeatsSummary;
        }

        await context.SaveChangesAsync();
    }

    private static async Task BackfillMissingArtistImagesAsync(
        CatalogDbContext context,
        IMusicMetadataService musicMetadataService)
    {
        var artists = await context.Artists.ToListAsync();
        var updated = false;

        foreach (var artist in artists)
        {
            if (!NeedsArtistImageBackfill(artist.ImageUrl))
            {
                continue;
            }

            var pictureUrl = await musicMetadataService.GetArtistPictureUrlAsync(artist.Name);
            if (!string.IsNullOrWhiteSpace(pictureUrl))
            {
                artist.ImageUrl = pictureUrl;
                updated = true;
            }
        }

        if (updated)
        {
            await context.SaveChangesAsync();
        }
    }

    private static bool NeedsArtistImageBackfill(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return true;
        }

        var trimmed = imageUrl.Trim();
        return trimmed.Contains("example.com", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains("placeholder", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains("placehold.co", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains("dummyimage.com", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task SeedAsync(CatalogDbContext context)
    {
        var now = DateTime.UtcNow;

        var vetustaMorla = CreateArtist(
            "Vetusta Morla",
            "Indie Rock",
            "Spain",
            "Indie rock band formed in 1998 in Tres Cantos, Madrid, and a leading name of Spanish-language independent rock.");
        var rosalia = CreateArtist(
            "Rosalía",
            "Flamenco Pop",
            "Spain",
            "Catalan singer and songwriter who blends flamenco with pop, R&B and urban music. Multiple Grammy winner.");

        var movistarArena = CreateVenue(
            "Movistar Arena",
            "Madrid",
            "Av. Felipe II, s/n, 28009 Madrid",
            17453,
            40.4240,
            -3.6717);
        var palauSantJordi = CreateVenue(
            "Palau Sant Jordi",
            "Barcelona",
            "Passeig Olímpic, 5-7, 08038 Barcelona",
            17960,
            41.3635,
            2.1526);

        var vetustaMorlaConcert = CreateConcert(
            Concert1Id,
            "Vetusta Morla - 2026 Tour",
            "Vetusta Morla presents their new tour at Movistar Arena in Madrid.",
            now.Date.AddDays(3).AddHours(ConcertStartHourUtc),
            ConcertStatus.Published,
            Concert1AvailableSeats,
            SeedPromoterId,
            vetustaMorla,
            movistarArena,
            now);
        var rosaliaConcert = CreateConcert(
            Concert2Id,
            "Rosalía - World Tour",
            "Rosalía brings her world tour to Palau Sant Jordi in Barcelona.",
            now.Date.AddDays(5).AddHours(ConcertStartHourUtc),
            ConcertStatus.Published,
            Concert2AvailableSeats,
            SeedPromoterId,
            rosalia,
            palauSantJordi,
            now);

        context.Artists.AddRange(vetustaMorla, rosalia);
        context.Venues.AddRange(movistarArena, palauSantJordi);
        context.Concerts.AddRange(vetustaMorlaConcert, rosaliaConcert);

        await context.SaveChangesAsync();
    }

    private static Artist CreateArtist(string name, string genre, string country, string bio, string? imageUrl = null) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Genre = genre,
        Country = country,
        Bio = bio,
        ImageUrl = imageUrl
    };

    private static Venue CreateVenue(
        string name,
        string city,
        string address,
        int capacity,
        double latitude,
        double longitude) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        City = city,
        Address = address,
        Capacity = capacity,
        Latitude = latitude,
        Longitude = longitude
    };

    private static Concert CreateConcert(
        Guid id,
        string title,
        string description,
        DateTime dateUtc,
        string status,
        int availableSeatsSummary,
        Guid promoterId,
        Artist artist,
        Venue venue,
        DateTime createdAtUtc) => new()
    {
        Id = id,
        Title = title,
        Description = description,
        DateUtc = dateUtc,
        Status = status,
        AvailableSeatsSummary = availableSeatsSummary,
        TotalSeatsSummary = availableSeatsSummary,
        PromoterId = promoterId,
        ArtistId = artist.Id,
        VenueId = venue.Id,
        CreatedAtUtc = createdAtUtc
    };
}