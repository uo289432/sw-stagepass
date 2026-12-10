using Microsoft.EntityFrameworkCore;
using WS.StagePass.Ticketing.Model;

namespace WS.StagePass.Ticketing.Data;

public class TicketingDbContext : DbContext
{
    public TicketingDbContext(DbContextOptions<TicketingDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<TicketZone> TicketZones => Set<TicketZone>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(u => u.PasswordHash)
                .IsRequired();

            entity.Property(u => u.Role)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(u => u.Email)
                .IsUnique();
        });

        modelBuilder.Entity<TicketZone>(entity =>
        {
            entity.HasKey(tz => tz.Id);

            entity.Property(tz => tz.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(tz => tz.Price)
                .HasPrecision(10, 2);

            entity.Property(tz => tz.Version)
                .IsRowVersion();
        });

        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.TotalPrice)
                .HasPrecision(10, 2);

            entity.Property(r => r.TicketCode)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(r => r.Status)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(r => r.IdempotencyKey)
                .HasMaxLength(200);

            entity.HasIndex(r => r.TicketCode)
                .IsUnique();

            entity.HasIndex(r => new { r.UserId, r.IdempotencyKey })
                .IsUnique()
                .HasFilter("\"IdempotencyKey\" IS NOT NULL");

            entity.HasOne(r => r.User)
                .WithMany(u => u.Reservations)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.TicketZone)
                .WithMany(tz => tz.Reservations)
                .HasForeignKey(r => r.TicketZoneId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

