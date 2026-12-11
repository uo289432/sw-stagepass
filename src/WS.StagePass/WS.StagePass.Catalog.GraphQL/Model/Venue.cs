namespace WS.StagePass.Catalog.Model;

public class Venue
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public ICollection<Concert> Concerts { get; set; } = new List<Concert>();
}

