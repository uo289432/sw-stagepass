using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WS.StagePass.Ticketing.Model;

namespace WS.StagePass.Ticketing.Data.Configurations;

public class TicketZoneConfiguration : IEntityTypeConfiguration<TicketZone>
{
    public void Configure(EntityTypeBuilder<TicketZone> builder)
    {
        builder.HasKey(tz => tz.Id);

        builder.Property(tz => tz.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(tz => tz.Price)
            .HasPrecision(10, 2);

        builder.Property(tz => tz.Version)
            .IsRowVersion();
    }
}