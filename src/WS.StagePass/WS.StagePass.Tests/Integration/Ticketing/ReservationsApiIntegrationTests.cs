using System.Net;
using System.Net.Http.Json;
using MassTransit.Testing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Tests.Integration.Factories;
using WS.StagePass.Ticketing.Data;
using WS.StagePass.Ticketing.Model;
using WS.StagePass.Ticketing.Payloads.Reservations;

namespace WS.StagePass.Tests.Integration.Ticketing;

[Trait("Category", "Integration")]
public class ReservationsApiIntegrationTests
{
    [Fact]
    public async Task GetMine_WithoutAuthorizationHeader_ReturnsUnauthorized()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/reservations/mine");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_AuthenticatedAsFan_ReturnsForbidden()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.FanUserId,
            "Fan",
            TicketingWebApplicationFactory.FanEmail,
            "StagePass Fan");

        // Act
        var response = await client.GetAsync("/api/reservations");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_AuthenticatedAsAdmin_ReturnsAllReservations()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var fanClient = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.FanUserId,
            "Fan",
            TicketingWebApplicationFactory.FanEmail,
            "StagePass Fan");

        var createResponse = await fanClient.PostAsJsonAsync(
            "/api/reservations",
            new CreateReservationRequest
            {
                TicketZoneId = TicketingWebApplicationFactory.SeedStandingZoneId,
                Quantity = 2
            });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.NotNull(created);

        using var adminClient = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.AdminUserId,
            "Admin",
            TicketingWebApplicationFactory.AdminEmail,
            "StagePass Admin");

        // Act
        var response = await adminClient.GetAsync("/api/reservations");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var allReservations = await response.Content.ReadFromJsonAsync<List<ReservationDto>>();
        Assert.NotNull(allReservations);
        Assert.Contains(allReservations, r => r.Id == created.Id);
    }

    [Fact]
    public async Task Create_ValidRequest_ReturnsCreatedPublishesEventAndAppearsInGetMineAndGetById()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.FanUserId,
            "Fan",
            TicketingWebApplicationFactory.FanEmail,
            "StagePass Fan");

        // Act
        var createResponse = await client.PostAsJsonAsync(
            "/api/reservations",
            new CreateReservationRequest
            {
                TicketZoneId = TicketingWebApplicationFactory.SeedStandingZoneId,
                Quantity = 2
            });

        // Assert - Create & Bus
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.NotNull(created);
        Assert.Equal(90.00m, created.TotalPrice);
        Assert.StartsWith("SP-", created.TicketCode);

        var harness = factory.Services.GetRequiredService<ITestHarness>();
        Assert.True(await harness.Published.Any<TicketsReservedEvent>(x =>
            x.Context.Message.ReservationId == created.Id
            && x.Context.Message.TicketZoneId == TicketingWebApplicationFactory.SeedStandingZoneId
            && x.Context.Message.Quantity == 2));

        // Assert - GetMine & GetById
        var mineResponse = await client.GetAsync("/api/reservations/mine");
        Assert.Equal(HttpStatusCode.OK, mineResponse.StatusCode);
        var mine = await mineResponse.Content.ReadFromJsonAsync<List<ReservationDto>>();
        Assert.NotNull(mine);
        Assert.Contains(mine, r => r.Id == created.Id);

        var byIdResponse = await client.GetAsync($"/api/reservations/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, byIdResponse.StatusCode);
        var byId = await byIdResponse.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.NotNull(byId);
        Assert.Equal(created.Id, byId.Id);
    }

    [Fact]
    public async Task Create_QuantityOutOfAllowedRange_ReturnsBadRequestValidationProblemDetails()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.FanUserId,
            "Fan",
            TicketingWebApplicationFactory.FanEmail,
            "StagePass Fan");

        var invalidRequest = new CreateReservationRequest
        {
            TicketZoneId = TicketingWebApplicationFactory.SeedStandingZoneId,
            Quantity = 11
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/reservations", invalidRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.Contains("Quantity", problem.Errors.Keys);
    }

    [Fact]
    public async Task Create_DuplicateIdempotencyKeyHeader_ReturnsSameReservationAndDeductsSeatsOnce()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.FanUserId,
            "Fan",
            TicketingWebApplicationFactory.FanEmail,
            "StagePass Fan");

        const string idempotencyKey = "idem-reservation-001";
        var request = new CreateReservationRequest
        {
            TicketZoneId = TicketingWebApplicationFactory.SeedStandingZoneId,
            Quantity = 3
        };

        // Act - First request
        using var firstMessage = new HttpRequestMessage(HttpMethod.Post, "/api/reservations")
        {
            Content = JsonContent.Create(request)
        };
        firstMessage.Headers.Add("Idempotency-Key", idempotencyKey);
        var firstResponse = await client.SendAsync(firstMessage);

        // Act - Second request with identical Idempotency-Key
        using var secondMessage = new HttpRequestMessage(HttpMethod.Post, "/api/reservations")
        {
            Content = JsonContent.Create(request)
        };
        secondMessage.Headers.Add("Idempotency-Key", idempotencyKey);
        var secondResponse = await client.SendAsync(secondMessage);

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var firstDto = await firstResponse.Content.ReadFromJsonAsync<ReservationDto>();
        var secondDto = await secondResponse.Content.ReadFromJsonAsync<ReservationDto>();

        Assert.NotNull(firstDto);
        Assert.NotNull(secondDto);
        Assert.Equal(firstDto.Id, secondDto.Id);
        Assert.Equal(firstDto.TicketCode, secondDto.TicketCode);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TicketingDbContext>();
        var zone = await dbContext.TicketZones.FirstAsync(z => z.Id == TicketingWebApplicationFactory.SeedStandingZoneId);
        var reservationCount = await dbContext.Reservations.CountAsync(r => r.IdempotencyKey == idempotencyKey);

        Assert.Equal(47, zone.AvailableSeats);
        Assert.Equal(1, reservationCount);
    }

    [Fact]
    public async Task Create_QuantityExceedingCapacity_ReturnsConflictWithProblemDetails()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.FanUserId,
            "Fan",
            TicketingWebApplicationFactory.FanEmail,
            "StagePass Fan");

        var request = new CreateReservationRequest
        {
            TicketZoneId = TicketingWebApplicationFactory.SeedLimitedVipZoneId,
            Quantity = 5
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/reservations", request);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(409, problem.Status);
    }

    [Fact]
    public async Task Cancel_ConfirmedReservationAsOwner_ReturnsNoContentRestoresSeatsAndPublishesEvent()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.FanUserId,
            "Fan",
            TicketingWebApplicationFactory.FanEmail,
            "StagePass Fan");

        var createResponse = await client.PostAsJsonAsync(
            "/api/reservations",
            new CreateReservationRequest
            {
                TicketZoneId = TicketingWebApplicationFactory.SeedStandingZoneId,
                Quantity = 2
            });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.NotNull(created);

        // Act
        var cancelResponse = await client.DeleteAsync($"/api/reservations/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, cancelResponse.StatusCode);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TicketingDbContext>();
        var zone = await dbContext.TicketZones.FirstAsync(z => z.Id == TicketingWebApplicationFactory.SeedStandingZoneId);
        var reservation = await dbContext.Reservations.FirstAsync(r => r.Id == created.Id);

        Assert.Equal(50, zone.AvailableSeats);
        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);

        var harness = factory.Services.GetRequiredService<ITestHarness>();
        Assert.True(await harness.Published.Any<TicketsCancelledEvent>(x =>
            x.Context.Message.ReservationId == created.Id
            && x.Context.Message.TicketZoneId == TicketingWebApplicationFactory.SeedStandingZoneId
            && x.Context.Message.Quantity == 2));
    }
}

