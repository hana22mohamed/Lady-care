
using ladycare.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Doctor> Doctors { get; set; }

        public DbSet<Specialization> Specializations { get; set; }

        public DbSet<Service> Services { get; set; }

        public DbSet<DoctorService> DoctorServices { get; set; }

        public DbSet<Appointment> Appointments { get; set; }

        public DbSet<DoctorAvailability> DoctorAvailabilities { get; set; }

        public DbSet<DoctorUnavailableDate> DoctorUnavailableDates { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // =====================================
            // APPOINTMENT CONFIGURATION
            // =====================================

            builder.Entity<Appointment>()
                .Property(a => a.Price)
                .HasPrecision(18, 2);

            builder.Entity<Appointment>()
                .HasOne(a => a.Patient)
                .WithMany()
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Appointment>()
                .HasOne(a => a.Doctor)
                .WithMany()
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Appointment>()
                .HasOne(a => a.Service)
                .WithMany()
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.NoAction);

            // =====================================
            // DOCTOR CONFIGURATION
            // =====================================

            builder.Entity<Doctor>()
                .HasOne(d => d.ApplicationUser)
                .WithOne()
                .HasForeignKey<Doctor>(d => d.ApplicationUserId);

            builder.Entity<Doctor>()
                .HasOne(d => d.Specialization)
                .WithMany(s => s.Doctors)
                .HasForeignKey(d => d.SpecializationId);

            builder.Entity<Doctor>()
                .Property(d => d.ConsultationFee)
                .HasPrecision(18, 2);

            // =====================================
            // DOCTOR SERVICE CONFIGURATION
            // =====================================

            builder.Entity<DoctorService>()
                .HasKey(ds => new { ds.DoctorId, ds.ServiceId });

            builder.Entity<DoctorService>()
                .HasOne(ds => ds.Doctor)
                .WithMany(d => d.DoctorServices)
                .HasForeignKey(ds => ds.DoctorId);

            builder.Entity<DoctorService>()
                .HasOne(ds => ds.Service)
                .WithMany(s => s.DoctorServices)
                .HasForeignKey(ds => ds.ServiceId);

            builder.Entity<DoctorService>()
                .Property(ds => ds.Price)
                .HasPrecision(18, 2);

            builder.Entity<Service>()
                .Property(s => s.Price)
                .HasPrecision(18, 2);

            // =====================================
            // DOCTOR AVAILABILITY CONFIGURATION
            // =====================================

            builder.Entity<DoctorAvailability>()
                .HasOne(da => da.Doctor)
                .WithMany()
                .HasForeignKey(da => da.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<DoctorAvailability>()
                .HasIndex(da => new
                {
                    da.DoctorId,
                    da.DayOfWeek
                })
                .IsUnique();

            builder.Entity<DoctorAvailability>()
                .Property(da => da.StartTime)
                .HasColumnType("time");

            builder.Entity<DoctorAvailability>()
                .Property(da => da.EndTime)
                .HasColumnType("time");

            builder.Entity<DoctorAvailability>()
                .Property(da => da.BreakStart)
                .HasColumnType("time");

            builder.Entity<DoctorAvailability>()
                .Property(da => da.BreakEnd)
                .HasColumnType("time");

            // =====================================
            // DOCTOR UNAVAILABLE DATES
            // =====================================

            builder.Entity<DoctorUnavailableDate>()
                .HasOne(ud => ud.Doctor)
                .WithMany()
                .HasForeignKey(ud => ud.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<DoctorUnavailableDate>()
                .Property(ud => ud.Date)
                .HasColumnType("date");

            builder.Entity<DoctorUnavailableDate>()
                .HasIndex(ud => new
                {
                    ud.DoctorId,
                    ud.Date
                })
                .IsUnique();
        }
    }
}
