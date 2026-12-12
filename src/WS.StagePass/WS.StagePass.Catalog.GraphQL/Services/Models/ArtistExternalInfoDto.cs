namespace WS.StagePass.Catalog.Services.Models;

public class ArtistExternalInfoDto
{
    public long? DeezerId { get; init; }
    public string? PictureUrl { get; init; }
    public int? FansCount { get; init; }
    public string? DeezerUrl { get; init; }
    public List<ArtistAlbumDto> TopAlbums { get; init; } = [];
    public List<ArtistTrackDto> TopTracks { get; init; } = [];
    public string Source { get; init; } = ArtistMetadataSource.Deezer;
}
