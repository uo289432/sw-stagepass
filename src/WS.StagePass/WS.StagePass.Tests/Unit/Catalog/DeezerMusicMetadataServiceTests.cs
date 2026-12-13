using System.Net;
using System.Text;
using System.Text.Json;
using AutoFixture;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using WS.StagePass.Catalog.Services;
using WS.StagePass.Catalog.Services.Models;
using WS.StagePass.Tests.Helpers;

namespace WS.StagePass.Tests.Unit.Catalog;

[Trait("Category", "Unit")]
public class DeezerMusicMetadataServiceTests
{
    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, int, HttpResponseMessage> responder) : HttpMessageHandler
    {
        private int _callCount;

        public int CallCount => _callCount;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var currentCall = Interlocked.Increment(ref _callCount);
            return Task.FromResult(responder(request, currentCall));
        }
    }

    private static HttpResponseMessage JsonResponse(object payload, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        new(statusCode)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };

    private static DeezerMusicMetadataService CreateService(
        HttpMessageHandler handler,
        out IMemoryCache memoryCache)
    {
        memoryCache = new MemoryCache(new MemoryCacheOptions());
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.deezer.com/")
        };

        return new DeezerMusicMetadataService(
            httpClient,
            memoryCache,
            Mock.Of<ILogger<DeezerMusicMetadataService>>());
    }

    private static HttpResponseMessage BuildSuccessDeezerResponse(
        HttpRequestMessage request,
        long artistId,
        string pictureUrl,
        int fansCount)
    {
        var path = request.RequestUri?.PathAndQuery ?? string.Empty;

        if (path.StartsWith("/search/artist", StringComparison.OrdinalIgnoreCase))
        {
            return JsonResponse(new
            {
                data = new[]
                {
                    new
                    {
                        id = artistId,
                        picture_xl = pictureUrl,
                        nb_fan = fansCount,
                        link = $"https://www.deezer.com/artist/{artistId}"
                    }
                }
            });
        }

        if (path.Contains($"/artist/{artistId}/albums", StringComparison.OrdinalIgnoreCase))
        {
            return JsonResponse(new
            {
                data = Enumerable.Range(1, 6).Select(i => new
                {
                    title = $"Album {i}",
                    release_date = $"202{i}-01-01",
                    cover_medium = $"https://cdn.deezer.com/album/{i}.jpg",
                    record_type = "album",
                    fans = 1000 - i
                })
            });
        }

        if (path.Contains($"/artist/{artistId}/top", StringComparison.OrdinalIgnoreCase))
        {
            return JsonResponse(new
            {
                data = Enumerable.Range(1, 5).Select(i => new
                {
                    title = $"Track {i}",
                    duration = 180 + i,
                    preview = $"https://cdn.deezer.com/preview/{i}.mp3"
                })
            });
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetArtistInfoAsync_ValidDeezerResponse_ReturnsMetadataWithLimitedAlbumsAndTracks()
    {
        // Arrange
        var fixture = TestHelpers.CreateFixture();
        var artistId = 27L;
        var expectedPictureUrl = $"https://cdn.deezer.com/artist/{fixture.Create<string>()}/xl.jpg";
        var expectedFansCount = 543210;

        var handler = new StubHttpMessageHandler((req, _) =>
            BuildSuccessDeezerResponse(req, artistId, expectedPictureUrl, expectedFansCount));

        var service = CreateService(handler, out var cache);
        using var _ = cache;

        // Act
        var result = await service.GetArtistInfoAsync("Daft Punk");

        // Assert
        Assert.Equal(ArtistMetadataSource.Deezer, result.Source);
        Assert.Equal(expectedPictureUrl, result.PictureUrl);
        Assert.Equal(expectedFansCount, result.FansCount);
        Assert.Equal(4, result.TopAlbums.Count);
        Assert.Equal(3, result.TopTracks.Count);
        Assert.Equal(3, handler.CallCount);
    }

    [Fact]
    public async Task GetArtistInfoAsync_CachedArtist_ReturnsCachedMetadataWithoutHttpRequests()
    {
        // Arrange
        var handler = new StubHttpMessageHandler((req, _) =>
            BuildSuccessDeezerResponse(req, artistId: 42L, "https://cdn.deezer.com/artist/42/xl.jpg", 120000));

        var service = CreateService(handler, out var cache);
        using var _ = cache;

        // Act
        var firstResult = await service.GetArtistInfoAsync("Coldplay");
        var callsAfterFirst = handler.CallCount;
        var secondResult = await service.GetArtistInfoAsync("  coldplay ");

        // Assert
        Assert.Equal(3, callsAfterFirst);
        Assert.Equal(callsAfterFirst, handler.CallCount);
        Assert.Equal(ArtistMetadataSource.Deezer, secondResult.Source);
        Assert.Equal(firstResult.PictureUrl, secondResult.PictureUrl);
        Assert.Equal(firstResult.FansCount, secondResult.FansCount);
    }

    [Fact]
    public async Task GetArtistInfoAsync_WhitespaceArtistName_ReturnsNotFoundWithoutHttpRequests()
    {
        // Arrange
        var handler = new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK));
        var service = CreateService(handler, out var cache);
        using var _ = cache;

        // Act
        var result = await service.GetArtistInfoAsync("   ");

        // Assert
        Assert.Equal(ArtistMetadataSource.NotFound, result.Source);
        Assert.Empty(result.TopAlbums);
        Assert.Empty(result.TopTracks);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task GetArtistInfoAsync_EmptyDeezerSearchResults_CachesAndReturnsNotFound()
    {
        // Arrange
        var handler = new StubHttpMessageHandler((_, _) => JsonResponse(new { data = Array.Empty<object>() }));
        var service = CreateService(handler, out var cache);
        using var _ = cache;

        // Act
        var firstResult = await service.GetArtistInfoAsync("Unknown Band");
        var secondResult = await service.GetArtistInfoAsync("Unknown Band");

        // Assert
        Assert.Equal(ArtistMetadataSource.NotFound, firstResult.Source);
        Assert.Equal(ArtistMetadataSource.NotFound, secondResult.Source);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetArtistInfoAsync_DeezerErrorPayload_ReturnsUncachedFallback()
    {
        // Arrange
        var handler = new StubHttpMessageHandler((_, _) => JsonResponse(new
        {
            error = new { type = "QuotaException", message = "Quota limit exceeded" }
        }));

        var service = CreateService(handler, out var cache);
        using var _ = cache;

        // Act
        var firstResult = await service.GetArtistInfoAsync("Muse");
        var secondResult = await service.GetArtistInfoAsync("Muse");

        // Assert
        Assert.Equal(ArtistMetadataSource.Fallback, firstResult.Source);
        Assert.Equal(ArtistMetadataSource.Fallback, secondResult.Source);
        Assert.Equal(2, handler.CallCount);
    }

    [Fact]
    public async Task GetArtistInfoAsync_HttpErrorResponse_ReturnsUncachedFallback()
    {
        // Arrange
        var handler = new StubHttpMessageHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var service = CreateService(handler, out var cache);
        using var _ = cache;

        // Act
        var firstResult = await service.GetArtistInfoAsync("Muse");
        var callsAfterFirst = handler.CallCount;
        var secondResult = await service.GetArtistInfoAsync("Muse");

        // Assert
        Assert.Equal(ArtistMetadataSource.Fallback, firstResult.Source);
        Assert.Empty(firstResult.TopAlbums);
        Assert.Empty(firstResult.TopTracks);

        Assert.Equal(ArtistMetadataSource.Fallback, secondResult.Source);
        Assert.Empty(secondResult.TopAlbums);
        Assert.Empty(secondResult.TopTracks);

        Assert.Equal(1, callsAfterFirst);
        Assert.Equal(2, handler.CallCount);
    }

    [Fact]
    public async Task GetArtistInfoAsync_NetworkException_ReturnsUncachedFallbackAndRecoversOnRetry()
    {
        // Arrange
        var handler = new StubHttpMessageHandler((req, callNumber) =>
        {
            if (callNumber == 1)
            {
                throw new HttpRequestException("Simulated network failure");
            }

            return BuildSuccessDeezerResponse(req, artistId: 99L, "https://cdn.deezer.com/artist/99/xl.jpg", 75000);
        });

        var service = CreateService(handler, out var cache);
        using var _ = cache;

        // Act
        var firstResult = await service.GetArtistInfoAsync("Radiohead");
        var callsAfterFailure = handler.CallCount;
        var secondResult = await service.GetArtistInfoAsync("Radiohead");

        // Assert
        Assert.Equal(ArtistMetadataSource.Fallback, firstResult.Source);
        Assert.Empty(firstResult.TopAlbums);
        Assert.Empty(firstResult.TopTracks);
        Assert.Equal(1, callsAfterFailure);

        Assert.Equal(ArtistMetadataSource.Deezer, secondResult.Source);
        Assert.Equal("https://cdn.deezer.com/artist/99/xl.jpg", secondResult.PictureUrl);
        Assert.Equal(75000, secondResult.FansCount);
        Assert.Equal(4, handler.CallCount);
    }

    [Fact]
    public async Task GetArtistPictureUrlAsync_CachedFullArtistInfo_ReusesPictureWithoutNewHttpRequests()
    {
        // Arrange
        const string expectedUrl = "https://cdn.deezer.com/artist/27/xl.jpg";
        var handler = new StubHttpMessageHandler((req, _) =>
            BuildSuccessDeezerResponse(req, artistId: 27L, expectedUrl, 500000));

        var service = CreateService(handler, out var cache);
        using var _ = cache;

        await service.GetArtistInfoAsync("Daft Punk");

        // Act
        var pictureUrl = await service.GetArtistPictureUrlAsync("daft punk");

        // Assert
        Assert.Equal(expectedUrl, pictureUrl);
        Assert.Equal(3, handler.CallCount);
    }

    [Fact]
    public async Task GetArtistPictureUrlAsync_UncachedArtist_FetchesCachesPictureAndSkipsAlbumAndTrackCalls()
    {
        // Arrange
        const string expectedUrl = "https://cdn.deezer.com/artist/77/xl.jpg";
        var handler = new StubHttpMessageHandler((req, _) =>
            BuildSuccessDeezerResponse(req, artistId: 77L, expectedUrl, 100000));

        var service = CreateService(handler, out var cache);
        using var _ = cache;

        // Act
        var firstUrl = await service.GetArtistPictureUrlAsync("Justice");
        var secondUrl = await service.GetArtistPictureUrlAsync("Justice");

        // Assert
        Assert.Equal(expectedUrl, firstUrl);
        Assert.Equal(expectedUrl, secondUrl);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetArtistPictureUrlAsync_HttpFailure_ReturnsNullWithoutCaching()
    {
        // Arrange
        var handler = new StubHttpMessageHandler((_, callNumber) =>
        {
            if (callNumber == 1)
            {
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            }

            return BuildSuccessDeezerResponse(
                new HttpRequestMessage(HttpMethod.Get, "https://api.deezer.com/search/artist?q=Phoenix&limit=1"),
                artistId: 88L,
                "https://cdn.deezer.com/artist/88/xl.jpg",
                85000);
        });

        var service = CreateService(handler, out var cache);
        using var _ = cache;

        // Act
        var failedUrl = await service.GetArtistPictureUrlAsync("Phoenix");
        var recoveredUrl = await service.GetArtistPictureUrlAsync("Phoenix");

        // Assert
        Assert.Null(failedUrl);
        Assert.Equal("https://cdn.deezer.com/artist/88/xl.jpg", recoveredUrl);
        Assert.Equal(2, handler.CallCount);
    }
}
