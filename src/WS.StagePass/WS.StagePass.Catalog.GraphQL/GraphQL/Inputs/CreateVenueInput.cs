namespace WS.StagePass.Catalog.GraphQL.Inputs;

public record CreateVenueInput(
    string Name,
    string City,
    string Address,
    int Capacity,
    double Latitude,
    double Longitude);

