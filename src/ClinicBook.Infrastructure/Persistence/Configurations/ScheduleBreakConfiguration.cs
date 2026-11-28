using ClinicBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicBook.Infrastructure.Persistence.Configurations;

public sealed class ScheduleBreakConfiguration : IEntityTypeConfiguration<ScheduleBreak>
{
    public void Configure(EntityTypeBuilder<ScheduleBreak> builder)
    {
        builder.ToTable("ScheduleBreaks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Label).HasMaxLength(100);
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.WorkingScheduleId);
        builder.HasQueryFilter(x => !x.IsDeleted);

        builder.HasOne(x => x.WorkingSchedule)
            .WithMany(x => x.Breaks)
            .HasForeignKey(x => x.WorkingScheduleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
