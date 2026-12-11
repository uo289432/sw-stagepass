namespace WS.StagePass.Catalog.GraphQL.Inputs;

public record UpdateConcertInput(
    Guid Id,
    string? Title = null,
    string? Description = null,
    DateTime? DateUtc = null,
    string? Status = null,
    int? AvailableSeatsSummary = null,
    Guid? ArtistId = null,
    Guid? VenueId = null);

