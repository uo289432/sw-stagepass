using Microsoft.EntityFrameworkCore;
using WS.StagePass.Ticketing.Model;

namespace WS.StagePass.Ticketing.Data;

public class TicketingDbContext(DbContextOptions<TicketingDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TicketZone> TicketZones => Set<TicketZone>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TicketingDbContext).Assembly);
    }
}