using Microsoft.EntityFrameworkCore;

namespace Internship.Modules.Students;

public static class StudentsMapping
{
    public static void ConfigureStudents(this ModelBuilder b)
    {
        var p = b.Entity<StudentProfile>();
        p.ToTable("student_profiles"); p.HasKey(x => x.UserId);
        p.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
        p.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(100);
        p.Property(x => x.MajorCode).HasColumnName("major_code").HasMaxLength(32);
        p.Property(x => x.YearOfStudy).HasColumnName("year_of_study");
        p.Property(x => x.YearOfStudyOther).HasColumnName("year_of_study_other").HasMaxLength(100);
        p.Property(x => x.Bio).HasColumnName("bio").HasMaxLength(2000);
        p.Property(x => x.PreferredStartDate).HasColumnName("preferred_start_date").HasColumnType("date");
        p.Property(x => x.PreferredDurationWeeks).HasColumnName("preferred_duration_weeks");
        p.Property(x => x.DefaultCvId).HasColumnName("default_cv_id").HasColumnType("uniqueidentifier");
        p.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
        p.HasOne<StudentCv>().WithMany().HasForeignKey(x => x.DefaultCvId).OnDelete(DeleteBehavior.Restrict);
        p.HasMany(x => x.Skills).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        p.HasMany(x => x.Provinces).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        p.HasMany(x => x.Modes).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        var s = b.Entity<StudentSkill>(); s.ToTable("student_skills"); s.HasKey(x => new { x.UserId, x.SkillCode });
        s.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("uniqueidentifier");
        s.Property(x => x.SkillCode).HasColumnName("skill_code").HasMaxLength(32);
        s.Property(x => x.ProofUrl).HasColumnName("proof_url").HasMaxLength(2048);
        var pr = b.Entity<StudentProvince>(); pr.ToTable("student_preferred_provinces"); pr.HasKey(x => new { x.UserId, x.ProvinceCode });
        pr.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("uniqueidentifier");
        pr.Property(x => x.ProvinceCode).HasColumnName("province_code").HasMaxLength(32);
        pr.Property(x => x.CityCodesJson).HasColumnName("city_codes_json").HasMaxLength(2000);
        var m = b.Entity<StudentMode>(); m.ToTable("student_preferred_modes"); m.HasKey(x => new { x.UserId, x.WorkMode });
        m.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("uniqueidentifier");
        m.Property(x => x.WorkMode).HasColumnName("work_mode").HasConversion<string>().HasMaxLength(16);
        var c = b.Entity<StudentCv>(); c.ToTable("student_cvs"); c.HasKey(x => x.Id);
        c.Property(x => x.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
        c.Property(x => x.StudentUserId).HasColumnName("student_user_id").HasColumnType("uniqueidentifier");
        c.Property(x => x.FileKey).HasColumnName("file_key").HasMaxLength(64); c.HasIndex(x => x.FileKey).IsUnique();
        c.Property(x => x.Filename).HasColumnName("filename").HasMaxLength(255);
        c.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(100);
        c.Property(x => x.PrivateNote).HasColumnName("private_note").HasMaxLength(1000);
        c.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(64);
        c.Property(x => x.SizeBytes).HasColumnName("size_bytes");
        c.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64);
        c.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(6)").HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        c.Property(x => x.ArchivedAt).HasColumnName("archived_at").HasColumnType("datetime2(6)").HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : (DateTime?)null);
        c.HasIndex(x => new { x.StudentUserId, x.ArchivedAt });
        c.HasOne<StudentProfile>().WithMany().HasForeignKey(x => x.StudentUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
