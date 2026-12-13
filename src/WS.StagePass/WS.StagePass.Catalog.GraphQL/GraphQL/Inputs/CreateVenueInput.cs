namespace WS.StagePass.Catalog.GraphQL.Inputs;

public record CreateVenueInput(
    string Name,
    string City,
    string Address,
    int Capacity);

