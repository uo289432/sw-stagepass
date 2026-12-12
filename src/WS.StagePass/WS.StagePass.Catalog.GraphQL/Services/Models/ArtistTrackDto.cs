namespace WS.StagePass.Catalog.Services.Models;

public record ArtistTrackDto(
    string Title,
    int DurationSeconds,
    string? PreviewUrl);

