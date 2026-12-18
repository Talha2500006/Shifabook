using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ShifaBook.Domain.Entities;

namespace ShifaBook.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ConsultationNote> ConsultationNotes => Set<ConsultationNote>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<KnowledgeDocument> KnowledgeDocuments => Set<KnowledgeDocument>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.ToTable("users");
            e.Property(u => u.FullName).HasColumnName("full_name").HasMaxLength(120).IsRequired();
            e.Property(u => u.Phone).HasColumnName("phone").HasMaxLength(30);
            e.Property(u => u.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(u => u.CreatedAt).HasColumnName("created_at");
        });

        builder.Entity<IdentityRole<Guid>>().ToTable("roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");

        builder.Entity<Patient>(e =>
        {
            e.ToTable("patients");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).HasColumnName("id");
            e.Property(p => p.UserId).HasColumnName("user_id").IsRequired();
            e.Property(p => p.FullName).HasColumnName("full_name").HasMaxLength(120).IsRequired().HasDefaultValue("");
            e.Property(p => p.DateOfBirth).HasColumnName("date_of_birth");
            e.Property(p => p.Gender).HasColumnName("gender").HasMaxLength(20);
            e.HasIndex(p => p.UserId).IsUnique();
            e.HasOne(p => p.User)
                .WithOne(u => u.Patient)
                .HasForeignKey<Patient>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Department>(e =>
        {
            e.ToTable("departments");
            e.HasKey(d => d.Id);
            e.Property(d => d.Id).HasColumnName("id");
            e.Property(d => d.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            e.Property(d => d.Description).HasColumnName("description").HasMaxLength(500);
            e.HasIndex(d => d.Name).IsUnique();
        });

        builder.Entity<Doctor>(e =>
        {
            e.ToTable("doctors");
            e.HasKey(d => d.Id);
            e.Property(d => d.Id).HasColumnName("id");
            e.Property(d => d.UserId).HasColumnName("user_id").IsRequired();
            e.Property(d => d.FullName).HasColumnName("full_name").HasMaxLength(120).IsRequired().HasDefaultValue("");
            e.Property(d => d.DepartmentId).HasColumnName("department_id").IsRequired();
            e.Property(d => d.DepartmentName).HasColumnName("department_name").HasMaxLength(100).IsRequired().HasDefaultValue("");
            e.Property(d => d.Qualification).HasColumnName("qualification").HasMaxLength(200);
            e.Property(d => d.ExperienceYears).HasColumnName("experience_years");
            e.Property(d => d.ConsultationFee).HasColumnName("consultation_fee").HasPrecision(10, 2);
            e.HasIndex(d => d.UserId).IsUnique();
            e.HasOne(d => d.User)
                .WithOne(u => u.Doctor)
                .HasForeignKey<Doctor>(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(d => d.Department)
                .WithMany(dep => dep.Doctors)
                .HasForeignKey(d => d.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<DoctorSchedule>(e =>
        {
            e.ToTable("doctor_schedules");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).HasColumnName("id");
            e.Property(s => s.DoctorId).HasColumnName("doctor_id").IsRequired();
            e.Property(s => s.DoctorName).HasColumnName("doctor_name").HasMaxLength(120).IsRequired().HasDefaultValue("");
            e.Property(s => s.DayOfWeek).HasColumnName("day_of_week").HasConversion<string>().HasMaxLength(15);
            e.Property(s => s.StartTime).HasColumnName("start_time");
            e.Property(s => s.EndTime).HasColumnName("end_time");
            e.Property(s => s.SlotMinutes).HasColumnName("slot_minutes");
            e.HasOne(s => s.Doctor)
                .WithMany(d => d.Schedules)
                .HasForeignKey(s => s.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Appointment>(e =>
        {
            e.ToTable("appointments");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).HasColumnName("id");
            e.Property(a => a.PatientId).HasColumnName("patient_id").IsRequired();
            e.Property(a => a.PatientName).HasColumnName("patient_name").HasMaxLength(120).IsRequired().HasDefaultValue("");
            e.Property(a => a.DoctorId).HasColumnName("doctor_id").IsRequired();
            e.Property(a => a.DoctorName).HasColumnName("doctor_name").HasMaxLength(120).IsRequired().HasDefaultValue("");
            e.Property(a => a.SlotStart).HasColumnName("slot_start").IsRequired();
            e.Property(a => a.SlotEnd).HasColumnName("slot_end").IsRequired();
            e.Property(a => a.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(a => a.Reason).HasColumnName("reason").HasMaxLength(500);
            e.Property(a => a.CreatedAt).HasColumnName("created_at");
            e.HasIndex(a => new { a.DoctorId, a.SlotStart })
                .IsUnique()
                .HasFilter("status <> 'Cancelled'");
            e.HasOne(a => a.Patient)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ConsultationNote>(e =>
        {
            e.ToTable("consultation_notes");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasColumnName("id");
            e.Property(c => c.AppointmentId).HasColumnName("appointment_id").IsRequired();
            e.Property(c => c.PatientName).HasColumnName("patient_name").HasMaxLength(120).IsRequired().HasDefaultValue("");
            e.Property(c => c.DoctorName).HasColumnName("doctor_name").HasMaxLength(120).IsRequired().HasDefaultValue("");
            e.Property(c => c.Diagnosis).HasColumnName("diagnosis").HasMaxLength(200).IsRequired();
            e.Property(c => c.Notes).HasColumnName("notes").HasMaxLength(2000).IsRequired();
            e.Property(c => c.CreatedAt).HasColumnName("created_at");
            e.HasIndex(c => c.AppointmentId).IsUnique();
            e.HasOne(c => c.Appointment)
                .WithOne(a => a.ConsultationNote)
                .HasForeignKey<ConsultationNote>(c => c.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(n => n.Id);
            e.Property(n => n.Id).HasColumnName("id");
            e.Property(n => n.UserId).HasColumnName("user_id").IsRequired();
            e.Property(n => n.RecipientName).HasColumnName("recipient_name").HasMaxLength(120).IsRequired().HasDefaultValue("");
            e.Property(n => n.AppointmentId).HasColumnName("appointment_id").IsRequired();
            e.Property(n => n.Message).HasColumnName("message").HasMaxLength(500).IsRequired();
            e.Property(n => n.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(n => n.CreatedAt).HasColumnName("created_at");
            e.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(n => n.Appointment)
                .WithMany(a => a.Notifications)
                .HasForeignKey(n => n.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        var isSqlite = Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true;
        if (isSqlite)
        {
            var dtoConverter = new DateTimeOffsetToBinaryConverter();
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                foreach (var prop in entityType.GetProperties())
                {
                    if (prop.ClrType == typeof(DateTimeOffset) || prop.ClrType == typeof(DateTimeOffset?))
                    {
                        prop.SetValueConverter(dtoConverter);
                    }
                }
            }
        }

        builder.Entity<KnowledgeDocument>(e =>
        {
            e.ToTable("knowledge_documents");
            e.HasKey(k => k.Id);
            e.Property(k => k.Id).HasColumnName("id");
            e.Property(k => k.DepartmentId).HasColumnName("department_id");
            e.Property(k => k.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            e.Property(k => k.Content).HasColumnName("content").IsRequired();

            var embeddingProp = e.Property(k => k.Embedding).HasColumnName("embedding");
            if (isSqlite)
            {
                var converter = new ValueConverter<double[]?, string?>(
                    v => v == null ? null : JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => v == null ? null : JsonSerializer.Deserialize<double[]>(v, (JsonSerializerOptions?)null));
                embeddingProp.HasConversion(converter);
            }
            else
            {
                embeddingProp.HasColumnType("double precision[]");
            }

            e.HasOne(k => k.Department)
                .WithMany(d => d.KnowledgeDocuments)
                .HasForeignKey(k => k.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
