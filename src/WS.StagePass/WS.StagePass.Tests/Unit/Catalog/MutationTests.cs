using HotChocolate;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Moq;
using WS.StagePass.Catalog.GraphQL;
using WS.StagePass.Catalog.GraphQL.Inputs;
using WS.StagePass.Catalog.Model;
using WS.StagePass.Catalog.Services;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;

namespace WS.StagePass.Tests.Unit.Catalog;

[Trait("Category", "Unit")]
public class MutationTests
{
    [Fact]
    public async Task CreateArtist_EmptyName_ThrowsInvalidInputGraphQLException()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var mutation = new Mutation();
        var input = new CreateArtistInput("   ", "Rock", "Spain", "Bio", null);

        // Act
        var ex = await Assert.ThrowsAsync<GraphQLException>(() =>
            mutation.CreateArtist(input, dbContext, Mock.Of<IMusicMetadataService>(), CancellationToken.None));

        // Assert
        Assert.Equal(GraphQLErrorCodes.InvalidInput, ex.Errors[0].Code);
    }

    [Fact]
    public async Task CreateArtist_WithoutExplicitImageUrl_FetchesImageFromMusicMetadataService()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var metadataMock = new Mock<IMusicMetadataService>();
        metadataMock
            .Setup(m => m.GetArtistPictureUrlAsync("Daft Punk", It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://cdn.deezer.com/artist/27/xl.jpg");

        var mutation = new Mutation();
        var input = new CreateArtistInput("  Daft Punk ", "Electronic", "France", "French duo", null);

        // Act
        var artist = await mutation.CreateArtist(input, dbContext, metadataMock.Object, CancellationToken.None);

        // Assert
        Assert.Equal("Daft Punk", artist.Name);
        Assert.Equal("https://cdn.deezer.com/artist/27/xl.jpg", artist.ImageUrl);
        metadataMock.Verify(m => m.GetArtistPictureUrlAsync("Daft Punk", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateVenue_NonPositiveCapacity_ThrowsInvalidInputGraphQLException()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var mutation = new Mutation();
        var input = new CreateVenueInput("Arena", "Madrid", "Street 1", 0);

        // Act
        var ex = await Assert.ThrowsAsync<GraphQLException>(() =>
            mutation.CreateVenue(input, dbContext, CancellationToken.None));

        // Assert
        Assert.Equal(GraphQLErrorCodes.InvalidInput, ex.Errors[0].Code);
    }

    [Fact]
    public async Task CreateConcert_PastDate_ThrowsInvalidDateGraphQLException()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var publishMock = new Mock<IPublishEndpoint>();
        var mutation = new Mutation();
        var principal = TestHelpers.CreateClaimsPrincipal(Guid.NewGuid(), UserRoles.Promoter);
        var input = new CreateConcertInput(
            "Past Show",
            "Description",
            DateTime.UtcNow.AddDays(-1),
            Guid.NewGuid(),
            Guid.NewGuid());

        // Act
        var ex = await Assert.ThrowsAsync<GraphQLException>(() =>
            mutation.CreateConcert(input, principal, dbContext, publishMock.Object, CancellationToken.None));

        // Assert
        Assert.Equal(GraphQLErrorCodes.InvalidDate, ex.Errors[0].Code);
        publishMock.Verify(p => p.Publish(It.IsAny<ConcertPublishedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateConcert_UnknownArtist_ThrowsArtistNotFoundGraphQLException()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var venue = new Venue { Id = Guid.NewGuid(), Name = "Arena", City = "Madrid", Address = "Addr", Capacity = 1000 };
        dbContext.Venues.Add(venue);
        await dbContext.SaveChangesAsync();

        var mutation = new Mutation();
        var principal = TestHelpers.CreateClaimsPrincipal(Guid.NewGuid(), UserRoles.Promoter);
        var input = new CreateConcertInput(
            "Future Show",
            "Description",
            DateTime.UtcNow.AddDays(30),
            Guid.NewGuid(),
            venue.Id);

        // Act
        var ex = await Assert.ThrowsAsync<GraphQLException>(() =>
            mutation.CreateConcert(input, principal, dbContext, Mock.Of<IPublishEndpoint>(), CancellationToken.None));

        // Assert
        Assert.Equal(GraphQLErrorCodes.ArtistNotFound, ex.Errors[0].Code);
    }

    [Fact]
    public async Task CreateConcert_UnknownVenue_ThrowsVenueNotFoundGraphQLException()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var artist = new Artist { Id = Guid.NewGuid(), Name = "Artist", Genre = "Rock", Country = "ES", Bio = "Bio" };
        dbContext.Artists.Add(artist);
        await dbContext.SaveChangesAsync();

        var mutation = new Mutation();
        var principal = TestHelpers.CreateClaimsPrincipal(Guid.NewGuid(), UserRoles.Promoter);
        var input = new CreateConcertInput(
            "Future Show",
            "Description",
            DateTime.UtcNow.AddDays(30),
            artist.Id,
            Guid.NewGuid());

        // Act
        var ex = await Assert.ThrowsAsync<GraphQLException>(() =>
            mutation.CreateConcert(input, principal, dbContext, Mock.Of<IPublishEndpoint>(), CancellationToken.None));

        // Assert
        Assert.Equal(GraphQLErrorCodes.VenueNotFound, ex.Errors[0].Code);
    }

    [Fact]
    public async Task CreateConcert_NullAvailableSeatsSummary_DefaultsSeatsToVenueCapacityAndPublishesEvent()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var artist = new Artist { Id = Guid.NewGuid(), Name = "Artist", Genre = "Rock", Country = "ES", Bio = "Bio" };
        var venue = new Venue { Id = Guid.NewGuid(), Name = "Arena", City = "Madrid", Address = "Addr", Capacity = 2500 };
        dbContext.Artists.Add(artist);
        dbContext.Venues.Add(venue);
        await dbContext.SaveChangesAsync();

        var publishMock = new Mock<IPublishEndpoint>();
        var promoterId = Guid.NewGuid();
        var principal = TestHelpers.CreateClaimsPrincipal(promoterId, UserRoles.Promoter);
        var mutation = new Mutation();
        var input = new CreateConcertInput(
            "Tour 2027",
            "Live concert",
            DateTime.UtcNow.AddMonths(2),
            artist.Id,
            venue.Id,
            AvailableSeatsSummary: null);

        // Act
        var concert = await mutation.CreateConcert(input, principal, dbContext, publishMock.Object, CancellationToken.None);

        // Assert
        Assert.Equal(2500, concert.TotalSeatsSummary);
        Assert.Equal(2500, concert.AvailableSeatsSummary);
        Assert.Equal(promoterId, concert.PromoterId);
        Assert.Equal(ConcertStatus.Published, concert.Status);

        publishMock.Verify(
            p => p.Publish(
                It.Is<ConcertPublishedEvent>(e =>
                    e.ConcertId == concert.Id
                    && e.Title == "Tour 2027"
                    && e.VenueCapacity == 2500),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateConcert_InvalidStatus_ThrowsInvalidStatusGraphQLException()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var promoterId = Guid.NewGuid();
        var artist = new Artist { Id = Guid.NewGuid(), Name = "Artist", Genre = "Rock", Country = "ES", Bio = "Bio" };
        var venue = new Venue { Id = Guid.NewGuid(), Name = "Arena", City = "Madrid", Address = "Addr", Capacity = 1000 };
        var concert = new Concert
        {
            Id = Guid.NewGuid(),
            Title = "Concert",
            Description = "Desc",
            DateUtc = DateTime.UtcNow.AddMonths(1),
            Status = ConcertStatus.Published,
            PromoterId = promoterId,
            ArtistId = artist.Id,
            VenueId = venue.Id
        };
        dbContext.Artists.Add(artist);
        dbContext.Venues.Add(venue);
        dbContext.Concerts.Add(concert);
        await dbContext.SaveChangesAsync();

        var mutation = new Mutation();
        var principal = TestHelpers.CreateClaimsPrincipal(promoterId, UserRoles.Promoter);
        var input = new UpdateConcertInput(concert.Id, Status: "Draft");

        // Act
        var ex = await Assert.ThrowsAsync<GraphQLException>(() =>
            mutation.UpdateConcert(input, principal, dbContext, CancellationToken.None));

        // Assert
        Assert.Equal(GraphQLErrorCodes.InvalidStatus, ex.Errors[0].Code);
    }

    [Fact]
    public async Task UpdateConcert_DifferentPromoterNotAdmin_ThrowsForbiddenGraphQLException()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var ownerPromoterId = Guid.NewGuid();
        var otherPromoterId = Guid.NewGuid();
        var artist = new Artist { Id = Guid.NewGuid(), Name = "Artist", Genre = "Rock", Country = "ES", Bio = "Bio" };
        var venue = new Venue { Id = Guid.NewGuid(), Name = "Arena", City = "Madrid", Address = "Addr", Capacity = 1000 };
        var concert = new Concert
        {
            Id = Guid.NewGuid(),
            Title = "Concert",
            Description = "Desc",
            DateUtc = DateTime.UtcNow.AddMonths(1),
            Status = ConcertStatus.Published,
            PromoterId = ownerPromoterId,
            ArtistId = artist.Id,
            VenueId = venue.Id
        };
        dbContext.Artists.Add(artist);
        dbContext.Venues.Add(venue);
        dbContext.Concerts.Add(concert);
        await dbContext.SaveChangesAsync();

        var mutation = new Mutation();
        var principal = TestHelpers.CreateClaimsPrincipal(otherPromoterId, UserRoles.Promoter);
        var input = new UpdateConcertInput(concert.Id, Title: "Hijacked");

        // Act
        var ex = await Assert.ThrowsAsync<GraphQLException>(() =>
            mutation.UpdateConcert(input, principal, dbContext, CancellationToken.None));

        // Assert
        Assert.Equal(GraphQLErrorCodes.Forbidden, ex.Errors[0].Code);
    }

    [Fact]
    public async Task CancelConcert_AdminForAnotherPromotersConcert_SetsStatusToCancelled()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var ownerPromoterId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var artist = new Artist { Id = Guid.NewGuid(), Name = "Artist", Genre = "Rock", Country = "ES", Bio = "Bio" };
        var venue = new Venue { Id = Guid.NewGuid(), Name = "Arena", City = "Madrid", Address = "Addr", Capacity = 1000 };
        var concert = new Concert
        {
            Id = Guid.NewGuid(),
            Title = "Concert",
            Description = "Desc",
            DateUtc = DateTime.UtcNow.AddMonths(1),
            Status = ConcertStatus.Published,
            PromoterId = ownerPromoterId,
            ArtistId = artist.Id,
            VenueId = venue.Id
        };
        dbContext.Artists.Add(artist);
        dbContext.Venues.Add(venue);
        dbContext.Concerts.Add(concert);
        await dbContext.SaveChangesAsync();

        var mutation = new Mutation();
        var principal = TestHelpers.CreateClaimsPrincipal(adminId, UserRoles.Admin);

        // Act
        var result = await mutation.CancelConcert(concert.Id, principal, dbContext, CancellationToken.None);

        // Assert
        Assert.Equal(ConcertStatus.Cancelled, result.Status);
        var persisted = await dbContext.Concerts.FirstAsync(c => c.Id == concert.Id);
        Assert.Equal(ConcertStatus.Cancelled, persisted.Status);
    }

    [Fact]
    public async Task CancelConcert_AlreadyCancelledConcert_ThrowsConcertAlreadyCancelledGraphQLException()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateCatalogDbContext();
        var promoterId = Guid.NewGuid();
        var artist = new Artist { Id = Guid.NewGuid(), Name = "Artist", Genre = "Rock", Country = "ES", Bio = "Bio" };
        var venue = new Venue { Id = Guid.NewGuid(), Name = "Arena", City = "Madrid", Address = "Addr", Capacity = 1000 };
        var concert = new Concert
        {
            Id = Guid.NewGuid(),
            Title = "Concert",
            Description = "Desc",
            DateUtc = DateTime.UtcNow.AddMonths(1),
            Status = ConcertStatus.Cancelled,
            PromoterId = promoterId,
            ArtistId = artist.Id,
            VenueId = venue.Id
        };
        dbContext.Artists.Add(artist);
        dbContext.Venues.Add(venue);
        dbContext.Concerts.Add(concert);
        await dbContext.SaveChangesAsync();

        var mutation = new Mutation();
        var principal = TestHelpers.CreateClaimsPrincipal(promoterId, UserRoles.Promoter);

        // Act
        var ex = await Assert.ThrowsAsync<GraphQLException>(() =>
            mutation.CancelConcert(concert.Id, principal, dbContext, CancellationToken.None));

        // Assert
        Assert.Equal(GraphQLErrorCodes.ConcertAlreadyCancelled, ex.Errors[0].Code);
    }
}

