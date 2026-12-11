using HotChocolate.Data;

namespace WS.StagePass.Catalog.Model;

public class Artist
{
    public Guid Id { get; set; }

    // Always project Name so GraphQL type extensions (e.g. externalInfo) work even when Name is not selected.
    [IsProjected(true)]
    public string Name { get; set; } = string.Empty;
    public string Genre { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }

    public ICollection<Concert> Concerts { get; set; } = new List<Concert>();
}

