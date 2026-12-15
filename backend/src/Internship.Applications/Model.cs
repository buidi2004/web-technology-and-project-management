using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Internship.Applications;

internal sealed class Submission
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid StudentUserId { get; init; }
    public Guid CvId { get; init; }
    public Guid PostId { get; init; }
    public required string TermCode { get; init; }
    public string? Note { get; init; }
    public ApplicationStatus Status { get; set; }
    public DateTime AppliedAt { get; init; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
internal sealed class StatusChange
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ApplicationId { get; init; }
    public Guid ActorUserId { get; init; }
    public ApplicationStatus? FromStatus { get; init; }
    public ApplicationStatus ToStatus { get; init; }
    public string? Reason { get; init; }
    public DateTime ChangedAt { get; init; }
}
internal sealed class Confirmation
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ApplicationId { get; init; }
    public Guid StudentUserId { get; init; }
    public required string TermCode { get; init; }
    public bool IsActive { get; set; } = true;
    public DateTime ConfirmedAt { get; init; }
    public DateTime? CancelledAt { get; set; }
    public long Version { get; set; } = 1;
}

public static class ApplicationModel
{
    public static void ConfigureApplications<TUser, TProfile, TPost, TCv>(this ModelBuilder model)
        where TUser : class where TProfile : class where TPost : class where TCv : class
    {
        var a = model.Entity<Submission>();
        a.ToTable("applications", t => t.HasCheckConstraint("ck_application_version", "version >= 1"));
        a.Property(x => x.TermCode).HasMaxLength(64);
        a.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
        a.Property(x => x.Note).HasMaxLength(2000);
        a.Property(x => x.Version).IsConcurrencyToken();
        a.HasIndex(x => new { x.StudentUserId, x.PostId }).IsUnique().HasDatabaseName("uq_student_post");
        a.HasIndex(x => new { x.StudentUserId, x.AppliedAt });
        a.HasIndex(x => new { x.PostId, x.Status, x.AppliedAt });
        a.HasOne<TProfile>().WithMany().HasForeignKey(x => x.StudentUserId).OnDelete(DeleteBehavior.Restrict);
        a.HasOne<TCv>().WithMany().HasForeignKey(x => x.CvId).OnDelete(DeleteBehavior.Restrict);
        a.HasOne<TPost>().WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Restrict);

        var h = model.Entity<StatusChange>();
        h.ToTable("application_status_history");
        h.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(16);
        h.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(16);
        h.Property(x => x.Reason).HasMaxLength(1000);
        h.HasIndex(x => new { x.ApplicationId, x.ChangedAt });
        h.HasOne<Submission>().WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        h.HasOne<TUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);

        var c = model.Entity<Confirmation>();
        c.ToTable("student_confirmations", t => t.HasCheckConstraint("ck_confirmation",
            "version >= 1 AND ((is_active = 1 AND cancelled_at IS NULL) OR (is_active = 0 AND cancelled_at IS NOT NULL))"));
        c.Property(x => x.TermCode).HasMaxLength(64);
        c.Property(x => x.Version).IsConcurrencyToken();
        c.HasOne<Submission>().WithOne().HasForeignKey<Confirmation>(x => x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        c.HasOne<TProfile>().WithMany().HasForeignKey(x => x.StudentUserId).OnDelete(DeleteBehavior.Restrict);
        c.Property<int?>("ActiveSlot").HasComputedColumnSql("IF(is_active, 1, NULL)", stored: true);
        c.HasIndex("StudentUserId", "TermCode", "ActiveSlot").IsUnique().HasDatabaseName("uq_active_term");

        Columns(a);
        Columns(h);
        Columns(c);
    }

    public static void Columns<T>(EntityTypeBuilder<T> entity) where T : class
    {
        foreach (var prop in entity.Metadata.GetProperties())
        {
            prop.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(prop.Name));
            var builder = entity.Property(prop.Name);
            if (prop.ClrType == typeof(Guid)) builder.HasColumnType("char(36)");
            if ((Nullable.GetUnderlyingType(prop.ClrType) ?? prop.ClrType) == typeof(DateTime))
                builder.HasColumnType("datetime(6)").HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                        v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc)));
        }
    }
}
