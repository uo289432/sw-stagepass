using WS.StagePass.Catalog.Services.Models;

namespace WS.StagePass.Catalog.Services;

public interface IMusicMetadataService
{
    Task<ArtistExternalInfoDto> GetArtistInfoAsync(string artistName, CancellationToken ct = default);
    Task<string?> GetArtistPictureUrlAsync(string artistName, CancellationToken ct = default);
}

