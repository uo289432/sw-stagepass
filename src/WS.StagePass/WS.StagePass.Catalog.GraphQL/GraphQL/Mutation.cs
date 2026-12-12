using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HotChocolate;
using HotChocolate.Authorization;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.GraphQL.Inputs;
using WS.StagePass.Catalog.Model;
using WS.StagePass.Catalog.Services;
using WS.StagePass.SharedContracts.Events;

namespace WS.StagePass.Catalog.GraphQL;

public class Mutation
{
    private static readonly string[] ValidStatuses =
    [
        ConcertStatus.Published,
        ConcertStatus.SoldOut,
        ConcertStatus.Cancelled
    ];

    [Authorize(Roles = new[] { UserRoles.Admin })]
    public async Task<Artist> CreateArtist(
        CreateArtistInput input,
        CatalogDbContext db,
        [Service] IMusicMetadataService musicMetadataService,
        CancellationToken cancellationToken)
    {
        RequireNonEmpty(input.Name, nameof(input.Name));
        RequireNonEmpty(input.Genre, nameof(input.Genre));
        RequireNonEmpty(input.Country, nameof(input.Country));
        RequireNonEmpty(input.Bio, nameof(input.Bio));

        var artistName = input.Name.Trim();
        var imageUrl = string.IsNullOrWhiteSpace(input.ImageUrl)
            ? await musicMetadataService.GetArtistPictureUrlAsync(artistName, cancellationToken)
            : input.ImageUrl.Trim();

        var artist = new Artist
        {
            Id = Guid.NewGuid(),
            Name = artistName,
            Genre = input.Genre.Trim(),
            Country = input.Country.Trim(),
            Bio = input.Bio.Trim(),
            ImageUrl = imageUrl
        };

        db.Artists.Add(artist);
        await db.SaveChangesAsync(cancellationToken);

        return artist;
    }

    [Authorize(Roles = new[] { UserRoles.Admin })]
    public async Task<Venue> CreateVenue(
        CreateVenueInput input,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        RequireNonEmpty(input.Name, nameof(input.Name));
        RequireNonEmpty(input.City, nameof(input.City));
        RequireNonEmpty(input.Address, nameof(input.Address));

        if (input.Capacity <= 0)
        {
            throw CreateError(GraphQLErrorCodes.InvalidInput, "Venue capacity must be greater than zero.");
        }

        if (input.Latitude is < -90 or > 90 || input.Longitude is < -180 or > 180)
        {
            throw CreateError(GraphQLErrorCodes.InvalidInput, "Venue coordinates are out of valid geographic range.");
        }

        var venue = new Venue
        {
            Id = Guid.NewGuid(),
            Name = input.Name.Trim(),
            City = input.City.Trim(),
            Address = input.Address.Trim(),
            Capacity = input.Capacity,
            Latitude = input.Latitude,
            Longitude = input.Longitude
        };

        db.Venues.Add(venue);
        await db.SaveChangesAsync(cancellationToken);

        return venue;
    }

    [Authorize(Roles = new[] { UserRoles.Promoter, UserRoles.Admin })]
    public async Task<Concert> CreateConcert(
        CreateConcertInput input,
        ClaimsPrincipal claimsPrincipal,
        CatalogDbContext db,
        [Service] IPublishEndpoint publishEndpoint,
        CancellationToken cancellationToken)
    {
        var promoterId = GetUserIdOrThrow(claimsPrincipal);

        RequireNonEmpty(input.Title, nameof(input.Title));
        RequireNonEmpty(input.Description, nameof(input.Description));

        if (input.AvailableSeatsSummary is < 0)
        {
            throw CreateError(GraphQLErrorCodes.InvalidInput, "Available seats summary cannot be negative.");
        }

        var dateUtc = NormalizeAndValidateFutureDate(input.DateUtc);
        var artist = await FindArtistOrThrowAsync(db, input.ArtistId, cancellationToken);
        var venue = await FindVenueOrThrowAsync(db, input.VenueId, cancellationToken);
        var initialAvailableSeats = input.AvailableSeatsSummary ?? venue.Capacity;

        var concert = new Concert
        {
            Id = Guid.NewGuid(),
            Title = input.Title.Trim(),
            Description = input.Description.Trim(),
            DateUtc = dateUtc,
            Status = ConcertStatus.Published,
            AvailableSeatsSummary = initialAvailableSeats,
            TotalSeatsSummary = initialAvailableSeats,
            PromoterId = promoterId,
            ArtistId = artist.Id,
            VenueId = venue.Id,
            CreatedAtUtc = DateTime.UtcNow,
            Artist = artist,
            Venue = venue
        };

        db.Concerts.Add(concert);
        await db.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(
            new ConcertPublishedEvent(
                concert.Id,
                concert.Title,
                concert.DateUtc,
                concert.AvailableSeatsSummary,
                concert.CreatedAtUtc),
            cancellationToken);

        return concert;
    }

    [Authorize(Roles = new[] { UserRoles.Promoter, UserRoles.Admin })]
    public async Task<Concert> UpdateConcert(
        UpdateConcertInput input,
        ClaimsPrincipal claimsPrincipal,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        var concert = await FindConcertWithDetailsOrThrowAsync(db, input.Id, cancellationToken);
        EnsureOwnershipOrAdmin(concert, claimsPrincipal);

        await ApplyConcertUpdatesAsync(concert, input, db, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return concert;
    }

    [Authorize(Roles = new[] { UserRoles.Promoter, UserRoles.Admin })]
    public async Task<Concert> CancelConcert(
        Guid id,
        ClaimsPrincipal claimsPrincipal,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        var concert = await FindConcertWithDetailsOrThrowAsync(db, id, cancellationToken);
        EnsureOwnershipOrAdmin(concert, claimsPrincipal);

        if (concert.Status == ConcertStatus.Cancelled)
        {
            throw CreateError(
                GraphQLErrorCodes.ConcertAlreadyCancelled,
                $"Concert '{id}' is already cancelled.");
        }

        concert.Status = ConcertStatus.Cancelled;
        await db.SaveChangesAsync(cancellationToken);

        return concert;
    }

    private static async Task ApplyConcertUpdatesAsync(
        Concert concert,
        UpdateConcertInput input,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        if (input.Title is not null)
        {
            RequireNonEmpty(input.Title, nameof(input.Title));
            concert.Title = input.Title.Trim();
        }

        if (input.Description is not null)
        {
            RequireNonEmpty(input.Description, nameof(input.Description));
            concert.Description = input.Description.Trim();
        }

        if (input.DateUtc.HasValue)
        {
            concert.DateUtc = NormalizeAndValidateFutureDate(input.DateUtc.Value);
        }

        if (input.Status is not null)
        {
            if (!ValidStatuses.Contains(input.Status, StringComparer.Ordinal))
            {
                throw CreateError(
                    GraphQLErrorCodes.InvalidStatus,
                    $"Status '{input.Status}' is invalid. Allowed values: {string.Join(", ", ValidStatuses)}.");
            }

            concert.Status = input.Status;
        }

        if (input.AvailableSeatsSummary.HasValue)
        {
            if (input.AvailableSeatsSummary.Value < 0)
            {
                throw CreateError(GraphQLErrorCodes.InvalidInput, "Available seats summary cannot be negative.");
            }

            concert.AvailableSeatsSummary = input.AvailableSeatsSummary.Value;
        }

        if (input.ArtistId.HasValue && input.ArtistId.Value != concert.ArtistId)
        {
            var artist = await FindArtistOrThrowAsync(db, input.ArtistId.Value, cancellationToken);
            concert.ArtistId = artist.Id;
            concert.Artist = artist;
        }

        if (input.VenueId.HasValue && input.VenueId.Value != concert.VenueId)
        {
            var venue = await FindVenueOrThrowAsync(db, input.VenueId.Value, cancellationToken);
            concert.VenueId = venue.Id;
            concert.Venue = venue;
        }
    }

    private static async Task<Artist> FindArtistOrThrowAsync(
        CatalogDbContext db,
        Guid artistId,
        CancellationToken cancellationToken) =>
        await db.Artists.FirstOrDefaultAsync(a => a.Id == artistId, cancellationToken)
        ?? throw CreateError(GraphQLErrorCodes.ArtistNotFound, $"Artist '{artistId}' does not exist.");

    private static async Task<Venue> FindVenueOrThrowAsync(
        CatalogDbContext db,
        Guid venueId,
        CancellationToken cancellationToken) =>
        await db.Venues.FirstOrDefaultAsync(v => v.Id == venueId, cancellationToken)
        ?? throw CreateError(GraphQLErrorCodes.VenueNotFound, $"Venue '{venueId}' does not exist.");

    private static async Task<Concert> FindConcertWithDetailsOrThrowAsync(
        CatalogDbContext db,
        Guid concertId,
        CancellationToken cancellationToken) =>
        await db.Concerts
            .Include(c => c.Artist)
            .Include(c => c.Venue)
            .FirstOrDefaultAsync(c => c.Id == concertId, cancellationToken)
        ?? throw CreateError(GraphQLErrorCodes.ConcertNotFound, $"Concert '{concertId}' does not exist.");

    private static Guid GetUserIdOrThrow(ClaimsPrincipal claimsPrincipal)
    {
        var sub = claimsPrincipal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? claimsPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!Guid.TryParse(sub, out var userId))
        {
            throw CreateError(
                GraphQLErrorCodes.Unauthorized,
                "Authenticated token does not contain a valid 'sub' user identifier.");
        }

        return userId;
    }

    private static void EnsureOwnershipOrAdmin(Concert concert, ClaimsPrincipal claimsPrincipal)
    {
        var userId = GetUserIdOrThrow(claimsPrincipal);

        if (claimsPrincipal.IsInRole(UserRoles.Admin) || concert.PromoterId == userId)
        {
            return;
        }

        throw CreateError(
            GraphQLErrorCodes.Forbidden,
            "You are not allowed to modify a concert owned by another promoter.");
    }

    private static DateTime NormalizeAndValidateFutureDate(DateTime value)
    {
        var dateUtc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        if (dateUtc <= DateTime.UtcNow)
        {
            throw CreateError(GraphQLErrorCodes.InvalidDate, "Concert date must be in the future.");
        }

        return dateUtc;
    }

    private static void RequireNonEmpty(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw CreateError(GraphQLErrorCodes.InvalidInput, $"{fieldName} is required and cannot be empty.");
        }
    }

    private static GraphQLException CreateError(string code, string message) =>
        new(ErrorBuilder.New()
            .SetMessage(message)
            .SetCode(code)
            .Build());
}

