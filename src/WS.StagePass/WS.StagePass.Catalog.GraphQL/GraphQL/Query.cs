using HotChocolate.Data;
using Microsoft.EntityFrameworkCore;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.Model;

namespace WS.StagePass.Catalog.GraphQL;

public class Query
{
    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Concert> GetConcerts(CatalogDbContext db) =>
        db.Concerts.AsNoTracking();

    public Task<Concert?> GetConcertById(
        Guid id,
        CatalogDbContext db,
        CancellationToken cancellationToken) =>
        db.Concerts
            .AsNoTracking()
            .Include(c => c.Artist)
            .Include(c => c.Venue)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Artist> GetArtists(CatalogDbContext db) =>
        db.Artists.AsNoTracking();

    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Venue> GetVenues(CatalogDbContext db) =>
        db.Venues.AsNoTracking();
}

