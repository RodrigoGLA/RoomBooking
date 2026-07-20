using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoomBooking.Domain.Entities;

namespace RoomBooking.Infrastructure.Persistence.Configurations;

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasMaxLength(10);
        builder.Property(r => r.Capacity).IsRequired();

        builder.HasData(
            new { Id = "A", Capacity = 4 },
            new { Id = "B", Capacity = 6 },
            new { Id = "C", Capacity = 8 },
            new { Id = "D", Capacity = 10 },
            new { Id = "E", Capacity = 12 });
    }
}
