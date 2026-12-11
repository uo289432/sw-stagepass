using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using WS.StagePass.Catalog.Services.Models;

namespace WS.StagePass.Catalog.Services;

public class MusicBrainzService(
    HttpClient httpClient,
    IMemoryCache cache,
    ILogger<MusicBrainzService> logger) : IMusicMetadataService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);
    private const int MaxTagsCount = 5;
    private const string FallbackDisambiguation = "External metadata temporarily unavailable.";

    public async Task<ArtistExternalInfoDto> GetArtistInfoAsync(string artistName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(artistName))
        {
            return CreateNotFound();
        }

        var normalizedName = artistName.Trim();
        var cacheKey = $"musicbrainz:artist:{normalizedName.ToLowerInvariant()}";

        if (cache.TryGetValue<ArtistExternalInfoDto>(cacheKey, out var cached) && cached is not null)
        {
            return cached;
        }

        try
        {
            var requestUri = $"artist/?query=artist:{Uri.EscapeDataString(normalizedName)}&fmt=json&limit=1";
            using var response = await httpClient.GetAsync(requestUri, ct);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            var result = ParseArtistResponse(document.RootElement);
            cache.Set(cacheKey, result, CacheDuration);

            return result;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to retrieve MusicBrainz metadata for artist '{ArtistName}'. Returning fallback.",
                normalizedName);

            // Fallback results are never cached so subsequent requests can recover once MusicBrainz is reachable.
            return CreateFallback();
        }
    }

    private static ArtistExternalInfoDto ParseArtistResponse(JsonElement root)
    {
        if (!root.TryGetProperty("artists", out var artistsElement)
            || artistsElement.ValueKind != JsonValueKind.Array
            || artistsElement.GetArrayLength() == 0)
        {
            return CreateNotFound();
        }

        var artistElement = artistsElement[0];

        return new ArtistExternalInfoDto
        {
            MusicBrainzId = GetOptionalString(artistElement, "id"),
            Type = GetOptionalString(artistElement, "type"),
            Country = GetOptionalString(artistElement, "country"),
            Disambiguation = GetOptionalString(artistElement, "disambiguation"),
            Tags = ExtractTopTags(artistElement),
            Source = ArtistMetadataSource.MusicBrainz
        };
    }

    private static List<string> ExtractTopTags(JsonElement artistElement)
    {
        if (!artistElement.TryGetProperty("tags", out var tagsElement)
            || tagsElement.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return tagsElement
            .EnumerateArray()
            .Where(t => t.ValueKind == JsonValueKind.Object)
            .Select(t => new
            {
                Name = GetOptionalString(t, "name"),
                Count = t.TryGetProperty("count", out var countProp) && countProp.TryGetInt32(out var count)
                    ? count
                    : 0
            })
            .Where(t => t.Name is not null)
            .OrderByDescending(t => t.Count)
            .Take(MaxTagsCount)
            .Select(t => t.Name!)
            .ToList();
    }

    private static string? GetOptionalString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var value = prop.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static ArtistExternalInfoDto CreateNotFound() => new()
    {
        Tags = [],
        Source = ArtistMetadataSource.NotFound
    };

    private static ArtistExternalInfoDto CreateFallback() => new()
    {
        Disambiguation = FallbackDisambiguation,
        Tags = [],
        Source = ArtistMetadataSource.Fallback
    };
}

