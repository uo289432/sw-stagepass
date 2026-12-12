using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using WS.StagePass.Catalog.Services.Models;

namespace WS.StagePass.Catalog.Services;

// Retrieves artist metadata, top albums, and top tracks from the public Deezer API with 24-hour caching.
public class DeezerMusicMetadataService(
    HttpClient httpClient,
    IMemoryCache cache,
    ILogger<DeezerMusicMetadataService> logger) : IMusicMetadataService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);
    private const int MaxAlbumsCount = 4;
    private const int MaxTracksCount = 3;

    public async Task<ArtistExternalInfoDto> GetArtistInfoAsync(string artistName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(artistName))
        {
            return CreateNotFound();
        }

        var normalizedName = artistName.Trim();
        var cacheKey = $"deezer:artist:{normalizedName.ToLowerInvariant()}";

        if (cache.TryGetValue<ArtistExternalInfoDto>(cacheKey, out var cached) && cached is not null)
        {
            return cached;
        }

        try
        {
            using var searchDoc = await FetchJsonAsync(
                $"search/artist?q={Uri.EscapeDataString(normalizedName)}&limit=1",
                ct);

            if (!TryGetDataArray(searchDoc.RootElement, out var artistsArray) || artistsArray.GetArrayLength() == 0)
            {
                var notFound = CreateNotFound();
                cache.Set(cacheKey, notFound, CacheDuration);
                return notFound;
            }

            var artist = artistsArray[0];
            var deezerId = GetOptionalInt64(artist, "id");
            if (deezerId is null)
            {
                var notFound = CreateNotFound();
                cache.Set(cacheKey, notFound, CacheDuration);
                return notFound;
            }

            var albumsTask = FetchTopAlbumsSafeAsync(deezerId.Value, normalizedName, ct);
            var tracksTask = FetchTopTracksSafeAsync(deezerId.Value, normalizedName, ct);
            await Task.WhenAll(albumsTask, tracksTask);

            var result = new ArtistExternalInfoDto
            {
                DeezerId = deezerId,
                PictureUrl = GetOptionalString(artist, "picture_xl") ?? GetOptionalString(artist, "picture_big"),
                FansCount = GetOptionalInt32(artist, "nb_fan"),
                DeezerUrl = GetOptionalString(artist, "link"),
                TopAlbums = albumsTask.Result,
                TopTracks = tracksTask.Result,
                Source = ArtistMetadataSource.Deezer
            };

            cache.Set(cacheKey, result, CacheDuration);
            return result;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to retrieve Deezer metadata for artist '{ArtistName}'. Returning fallback.",
                normalizedName);

            // Fallback results are never cached so subsequent requests can recover once Deezer is reachable.
            return CreateFallback();
        }
    }

    public async Task<string?> GetArtistPictureUrlAsync(string artistName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(artistName))
        {
            return null;
        }

        var normalizedName = artistName.Trim();
        var loweredName = normalizedName.ToLowerInvariant();
        var fullCacheKey = $"deezer:artist:{loweredName}";

        if (cache.TryGetValue<ArtistExternalInfoDto>(fullCacheKey, out var cachedInfo)
            && cachedInfo is not null
            && cachedInfo.Source != ArtistMetadataSource.Fallback)
        {
            return cachedInfo.PictureUrl;
        }

        var pictureCacheKey = $"deezer:artist-pic:{loweredName}";
        if (cache.TryGetValue<string?>(pictureCacheKey, out var cachedPicture))
        {
            return cachedPicture;
        }

        try
        {
            using var searchDoc = await FetchJsonAsync(
                $"search/artist?q={Uri.EscapeDataString(normalizedName)}&limit=1",
                ct);

            if (!TryGetDataArray(searchDoc.RootElement, out var artistsArray) || artistsArray.GetArrayLength() == 0)
            {
                cache.Set<string?>(pictureCacheKey, null, CacheDuration);
                return null;
            }

            var artist = artistsArray[0];
            var pictureUrl = GetOptionalString(artist, "picture_xl") ?? GetOptionalString(artist, "picture_big");

            cache.Set(pictureCacheKey, pictureUrl, CacheDuration);
            return pictureUrl;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to retrieve Deezer picture URL for artist '{ArtistName}'.",
                normalizedName);
            return null;
        }
    }

    private async Task<List<ArtistAlbumDto>> FetchTopAlbumsSafeAsync(long artistId, string artistName, CancellationToken ct)
    {
        try
        {
            using var doc = await FetchJsonAsync($"artist/{artistId}/albums?limit=10", ct);
            if (!TryGetDataArray(doc.RootElement, out var data))
            {
                return [];
            }

            var candidates = data
                .EnumerateArray()
                .Where(item => item.ValueKind == JsonValueKind.Object)
                .Select(item => new
                {
                    Title = GetOptionalString(item, "title"),
                    ReleaseDate = GetOptionalString(item, "release_date"),
                    CoverUrl = GetOptionalString(item, "cover_medium"),
                    RecordType = GetOptionalString(item, "record_type"),
                    Fans = GetOptionalInt32(item, "fans") ?? 0
                })
                .Where(a => a.Title is not null)
                .ToList();

            var albumsOnly = candidates
                .Where(a => string.Equals(a.RecordType, "album", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var source = albumsOnly.Count > 0 ? albumsOnly : candidates;

            return source
                .OrderByDescending(a => a.ReleaseDate ?? string.Empty, StringComparer.Ordinal)
                .ThenByDescending(a => a.Fans)
                .DistinctBy(a => a.Title!.Trim().ToLowerInvariant())
                .Take(MaxAlbumsCount)
                .Select(a => new ArtistAlbumDto(a.Title!, a.ReleaseDate, a.CoverUrl))
                .ToList();
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to retrieve Deezer albums for artist '{ArtistName}' (DeezerId={DeezerId}).",
                artistName,
                artistId);
            return [];
        }
    }

    private async Task<List<ArtistTrackDto>> FetchTopTracksSafeAsync(long artistId, string artistName, CancellationToken ct)
    {
        try
        {
            using var doc = await FetchJsonAsync($"artist/{artistId}/top?limit=3", ct);
            if (!TryGetDataArray(doc.RootElement, out var data))
            {
                return [];
            }

            return data
                .EnumerateArray()
                .Where(item => item.ValueKind == JsonValueKind.Object)
                .Select(item => new
                {
                    Title = GetOptionalString(item, "title"),
                    DurationSeconds = GetOptionalInt32(item, "duration") ?? 0,
                    PreviewUrl = GetOptionalString(item, "preview")
                })
                .Where(t => t.Title is not null)
                .Take(MaxTracksCount)
                .Select(t => new ArtistTrackDto(t.Title!, t.DurationSeconds, t.PreviewUrl))
                .ToList();
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to retrieve Deezer top tracks for artist '{ArtistName}' (DeezerId={DeezerId}).",
                artistName,
                artistId);
            return [];
        }
    }

    private async Task<JsonDocument> FetchJsonAsync(string relativeUri, CancellationToken ct)
    {
        using var response = await httpClient.GetAsync(relativeUri, ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        if (document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty("error", out _))
        {
            document.Dispose();
            throw new HttpRequestException($"Deezer API returned an error payload for '{relativeUri}'.");
        }

        return document;
    }

    private static bool TryGetDataArray(JsonElement root, out JsonElement dataArray)
    {
        if (root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("data", out dataArray)
            && dataArray.ValueKind == JsonValueKind.Array)
        {
            return true;
        }

        dataArray = default;
        return false;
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

    private static int? GetOptionalInt32(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var prop)
        && prop.ValueKind == JsonValueKind.Number
        && prop.TryGetInt32(out var value)
            ? value
            : null;

    private static long? GetOptionalInt64(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var prop)
        && prop.ValueKind == JsonValueKind.Number
        && prop.TryGetInt64(out var value)
            ? value
            : null;

    private static ArtistExternalInfoDto CreateNotFound() => new()
    {
        TopAlbums = [],
        TopTracks = [],
        Source = ArtistMetadataSource.NotFound
    };

    private static ArtistExternalInfoDto CreateFallback() => new()
    {
        TopAlbums = [],
        TopTracks = [],
        Source = ArtistMetadataSource.Fallback
    };
}

