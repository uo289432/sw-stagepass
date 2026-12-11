namespace WS.StagePass.Catalog.GraphQL;

public static class GraphQLErrorCodes
{
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string InvalidInput = "INVALID_INPUT";
    public const string InvalidDate = "INVALID_DATE";
    public const string InvalidStatus = "INVALID_STATUS";
    public const string ArtistNotFound = "ARTIST_NOT_FOUND";
    public const string VenueNotFound = "VENUE_NOT_FOUND";
    public const string ConcertNotFound = "CONCERT_NOT_FOUND";
    public const string ConcertAlreadyCancelled = "CONCERT_ALREADY_CANCELLED";
}

