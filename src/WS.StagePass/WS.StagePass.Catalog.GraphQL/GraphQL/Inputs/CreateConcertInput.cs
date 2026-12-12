namespace WS.StagePass.Catalog.GraphQL.Inputs;

public record CreateConcertInput(
    string Title,
    string Description,
    DateTime DateUtc,
    Guid ArtistId,
    Guid VenueId,
    int? AvailableSeatsSummary = null);
