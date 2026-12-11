using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WS.StagePass.Catalog.Model;

namespace WS.StagePass.Catalog.Data.Configurations;

public class ConcertConfiguration : IEntityTypeConfiguration<Concert>
{
    public void Configure(EntityTypeBuilder<Concert> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Title).IsRequired().HasMaxLength(200);
        builder.Property(c => c.Description).IsRequired().HasMaxLength(4000);
        builder.Property(c => c.Status).IsRequired().HasMaxLength(20);

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Concert_Status",
            $"\"Status\" IN ('{ConcertStatus.Published}', '{ConcertStatus.SoldOut}', '{ConcertStatus.Cancelled}')"));

        builder.HasOne(c => c.Artist)
            .WithMany(a => a.Concerts)
            .HasForeignKey(c => c.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Venue)
            .WithMany(v => v.Concerts)
            .HasForeignKey(c => c.VenueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.DateUtc);
    }
}