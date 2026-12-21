using Bookings.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookings.Infrastructure.Persistence;

internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("bookings");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id)
            .HasColumnName("id")
            .HasConversion(id => id.Value, value => new BookingId(value))
            .ValueGeneratedNever();

        builder.Property(b => b.ResourceId)
            .HasColumnName("resource_id")
            .HasConversion(id => id.Value, value => new ResourceId(value))
            .HasMaxLength(ResourceId.MaxLength)
            .IsRequired();

        builder.Property(b => b.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(b => b.CreatedAt).HasColumnName("created_at").IsRequired();

        // Token de concurrencia optimista: Npgsql lo mapea a la columna de sistema xmin de PostgreSQL.
        builder.Property(b => b.Version).IsRowVersion();

        builder.OwnsOne(b => b.Customer, customer =>
        {
            customer.Property(c => c.Name)
                .HasColumnName("customer_name")
                .HasMaxLength(Customer.NameMaxLength)
                .IsRequired();

            customer.Property(c => c.Email)
                .HasColumnName("customer_email")
                .HasConversion(email => email.Value, value => new Email(value))
                .HasMaxLength(Email.MaxLength)
                .IsRequired();
        });
        builder.Navigation(b => b.Customer).IsRequired();

        builder.OwnsOne(b => b.Period, period =>
        {
            period.Property(p => p.Start).HasColumnName("start_utc").IsRequired();
            period.Property(p => p.End).HasColumnName("end_utc").IsRequired();
        });
        builder.Navigation(b => b.Period).IsRequired();



        builder.HasIndex(b => b.ResourceId);
    }
}
