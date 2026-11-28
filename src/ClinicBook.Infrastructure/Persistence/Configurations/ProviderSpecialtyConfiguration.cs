using ClinicBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicBook.Infrastructure.Persistence.Configurations;

public sealed class ProviderSpecialtyConfiguration : IEntityTypeConfiguration<ProviderSpecialty>
{
    public void Configure(EntityTypeBuilder<ProviderSpecialty> builder)
    {
        builder.ToTable("ProviderSpecialties");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.ProviderId);
        builder.HasIndex(x => x.SpecialtyId);
        builder.HasIndex(x => new { x.ProviderId, x.SpecialtyId }).IsUnique();
        builder.HasQueryFilter(x => !x.IsDeleted);

        builder.HasOne(x => x.Provider)
            .WithMany(x => x.ProviderSpecialties)
            .HasForeignKey(x => x.ProviderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Specialty)
            .WithMany(x => x.ProviderSpecialties)
            .HasForeignKey(x => x.SpecialtyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
