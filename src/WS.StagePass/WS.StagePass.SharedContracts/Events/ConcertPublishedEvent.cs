namespace WS.StagePass.SharedContracts.Events;

public record ConcertPublishedEvent(
    Guid ConcertId,
    string Title,
    DateTime DateUtc,
    int VenueCapacity,
    DateTime PublishedAtUtc);

