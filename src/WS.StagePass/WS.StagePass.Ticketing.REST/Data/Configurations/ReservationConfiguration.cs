using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WS.StagePass.Ticketing.Model;

namespace WS.StagePass.Ticketing.Data.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TotalPrice)
            .HasPrecision(10, 2);

        builder.Property(r => r.TicketCode)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(r => r.IdempotencyKey)
            .HasMaxLength(200);

        builder.HasIndex(r => r.TicketCode)
            .IsUnique();

        builder.HasIndex(r => new { r.UserId, r.IdempotencyKey })
            .IsUnique()
            .HasFilter("\"IdempotencyKey\" IS NOT NULL");

        builder.HasOne(r => r.User)
            .WithMany(u => u.Reservations)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.TicketZone)
            .WithMany(tz => tz.Reservations)
            .HasForeignKey(r => r.TicketZoneId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}