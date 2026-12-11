namespace WS.StagePass.Catalog.Services.Models;

public class ArtistExternalInfoDto
{
    public string? MusicBrainzId { get; init; }
    public string? Type { get; init; }
    public string? Country { get; init; }
    public string? Disambiguation { get; init; }
    public List<string> Tags { get; init; } = [];
    public string Source { get; init; } = ArtistMetadataSource.MusicBrainz;
}

