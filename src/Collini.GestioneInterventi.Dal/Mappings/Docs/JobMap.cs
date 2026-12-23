using Collini.GestioneInterventi.Domain.Docs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Collini.GestioneInterventi.Dal.Mappings.Docs;

public class JobMap : BaseEntityMapping<Job>
{
    public override void Configure(EntityTypeBuilder<Job> builder)
    {
        base.Configure(builder);

        builder.ToTable("Jobs", "Docs");

        // contatori e griglie per stato
        builder.HasIndex(e => e.Status)
            .IncludeProperties(e => new { e.Number, e.ExpirationDate, e.IsDeleted });

        builder.Property(e => e.Description)
            .IsRequired();

        builder.HasMany(e => e.Notes)
            .WithOne(e => e.Job)
            .HasForeignKey(e => e.JobId)
            .OnDelete(DeleteBehavior.ClientCascade)
            .IsRequired(false);

        builder.HasMany(e => e.Quotations)
            .WithOne(e => e.Job)
            .HasForeignKey(e => e.JobId)
            .OnDelete(DeleteBehavior.ClientCascade)
            .IsRequired();

        builder.HasMany(e => e.Orders)
            .WithOne(e => e.Job)
            .HasForeignKey(e => e.JobId)
            .OnDelete(DeleteBehavior.ClientCascade)
            .IsRequired();

        builder.HasMany(e => e.Activities)
            .WithOne(e => e.Job)
            .HasForeignKey(e => e.JobId)
            .OnDelete(DeleteBehavior.ClientCascade)
            .IsRequired();
    }
}