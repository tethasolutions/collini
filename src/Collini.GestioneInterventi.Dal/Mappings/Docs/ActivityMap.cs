using Collini.GestioneInterventi.Domain.Docs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Collini.GestioneInterventi.Dal.Mappings.Docs;

public class ActivityMap : BaseEntityMapping<Activity>
{
    public override void Configure(EntityTypeBuilder<Activity> builder)
    {
        base.Configure(builder);

        builder.ToTable("Activities", "Docs");

        // calendario (periodo visibile)
        builder.HasIndex(e => new { e.End, e.Start })
            .IncludeProperties(e => new { e.OperatorId, e.IsDeleted });

        // contatori e commesse in lavorazione
        builder.HasIndex(e => e.Status)
            .IncludeProperties(e => new { e.JobId, e.End, e.IsDeleted });

        builder.Property(e => e.Description)
            .IsRequired();

        builder.HasMany(e => e.Notes)
            .WithOne(e => e.Activity)
            .HasForeignKey(e => e.ActivityId)
            .OnDelete(DeleteBehavior.ClientCascade)
            .IsRequired(false);
    }
}