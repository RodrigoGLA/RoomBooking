using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoomBooking.Domain.Entities;
using RoomBooking.Infrastructure.Identity;

namespace RoomBooking.Infrastructure.Persistence.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.RoomId).HasMaxLength(10).IsRequired();
        builder.Property(a => a.Title).HasMaxLength(200).IsRequired();
        builder.Property(a => a.AttendeeCount).IsRequired();
        builder.Property(a => a.Status).IsRequired();
        builder.Property(a => a.CreatedAtUtc).IsRequired();

        builder.OwnsOne(a => a.Range, range =>
        {
            range.Property(r => r.Start).HasColumnName("Start").IsRequired();
            range.Property(r => r.End).HasColumnName("End").IsRequired();
        });

        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(a => a.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
