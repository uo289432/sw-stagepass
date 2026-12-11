using HotChocolate;
using HotChocolate.Types;
using WS.StagePass.Catalog.Model;
using WS.StagePass.Catalog.Services;
using WS.StagePass.Catalog.Services.Models;

namespace WS.StagePass.Catalog.GraphQL.Types;

[ExtendObjectType(typeof(Artist))]
public class ArtistExtensions
{
    public async Task<ArtistExternalInfoDto?> GetExternalInfoAsync(
        [Parent] Artist artist,
        [Service] IMusicMetadataService musicMetadataService,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(artist.Name))
        {
            return null;
        }

        return await musicMetadataService.GetArtistInfoAsync(artist.Name, ct);
    }
}

