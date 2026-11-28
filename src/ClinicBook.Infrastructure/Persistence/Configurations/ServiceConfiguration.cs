using ClinicBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicBook.Infrastructure.Persistence.Configurations;

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("Services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.ClinicId);
        builder.HasIndex(x => x.ProviderId);
        builder.HasIndex(x => x.IsActive);
        builder.HasQueryFilter(x => !x.IsDeleted);

        builder.HasOne(x => x.Clinic)
            .WithMany(x => x.Services)
            .HasForeignKey(x => x.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Provider)
            .WithMany(x => x.Services)
            .HasForeignKey(x => x.ProviderId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
