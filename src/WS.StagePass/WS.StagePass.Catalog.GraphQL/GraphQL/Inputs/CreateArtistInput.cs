namespace WS.StagePass.Catalog.GraphQL.Inputs;

public record CreateArtistInput(
    string Name,
    string Genre,
    string Country,
    string Bio,
    string? ImageUrl);

