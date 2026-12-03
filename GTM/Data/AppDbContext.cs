using Microsoft.EntityFrameworkCore;
using GTM.Models;

namespace GTM.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Well> Wells { get; set; }
        public DbSet<Measurement> Measurements { get; set; }
        public DbSet<Plast> Plasts { get; set; }
        public DbSet<PlastMeasurement> PlastMeasurements { get; set; }
        public DbSet<GtmModel> GtmModels { get; set; }
        public DbSet<ModelFile> ModelFiles { get; set; }
        public DbSet<ConstructorJob> ConstructorJobs { get; set; }
        public DbSet<AppUser> AppUsers { get; set; }
        public DbSet<PvtProperty> PvtProperties { get; set; }
        public DbSet<GtmIntervention> GtmInterventions { get; set; }
        public DbSet<InterventionProgram> InterventionPrograms { get; set; }
        public DbSet<AnalysisRun> AnalysisRuns { get; set; }
        public DbSet<FieldReport> FieldReports { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Well>()
                .HasKey(well => new { well.ModelId, well.Id });

            modelBuilder.Entity<Plast>()
                .HasKey(plast => new { plast.ModelId, plast.Id });

            modelBuilder.Entity<AppUser>()
                .HasIndex(user => user.Login)
                .IsUnique();

            modelBuilder.Entity<GtmModel>()
                .HasMany(model => model.Wells)
                .WithOne(well => well.Model)
                .HasForeignKey(well => well.ModelId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GtmModel>()
                .HasMany(model => model.Plasts)
                .WithOne(plast => plast.Model)
                .HasForeignKey(plast => plast.ModelId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GtmModel>()
                .HasMany(model => model.PvtProperties)
                .WithOne(item => item.Model)
                .HasForeignKey(item => item.ModelId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GtmModel>()
                .HasMany(model => model.Interventions)
                .WithOne(item => item.Model)
                .HasForeignKey(item => item.ModelId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Well>()
                .HasMany(well => well.Measurements)
                .WithOne(measurement => measurement.Well)
                .HasForeignKey(measurement => new { measurement.ModelId, measurement.WellId })
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Plast>()
                .HasMany(plast => plast.Measurements)
                .WithOne(item => item.Plast)
                .HasForeignKey(item => new { item.ModelId, item.PlastId })
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Plast>()
                .HasMany(plast => plast.Wells)
                .WithOne(well => well.Plast)
                .HasForeignKey(well => new { well.ModelId, well.PlastId })
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PlastMeasurement>()
                .HasIndex(item => new { item.ModelId, item.PlastId, item.Date });

            modelBuilder.Entity<Measurement>()
                .HasIndex(item => new { item.ModelId, item.WellId, item.Date });

            modelBuilder.Entity<GtmModel>()
                .HasMany(model => model.Files)
                .WithOne(file => file.Model)
                .HasForeignKey(file => file.ModelId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GtmModel>()
                .HasMany(model => model.Jobs)
                .WithOne(job => job.Model)
                .HasForeignKey(job => job.ModelId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ConstructorJob>()
                .HasMany(job => job.AnalysisRuns)
                .WithOne(run => run.Job)
                .HasForeignKey(run => run.JobId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ConstructorJob>()
                .HasMany(job => job.Reports)
                .WithOne(report => report.Job)
                .HasForeignKey(report => report.JobId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ConstructorJob>()
                .HasMany(job => job.Interventions)
                .WithOne(item => item.Job)
                .HasForeignKey(item => item.JobId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<InterventionProgram>()
                .HasMany(program => program.Items)
                .WithOne(item => item.Program)
                .HasForeignKey(item => item.ProgramId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GtmModel>()
                .HasMany<InterventionProgram>()
                .WithOne(program => program.Model)
                .HasForeignKey(program => program.ModelId)
                .OnDelete(DeleteBehavior.Cascade);

            base.OnModelCreating(modelBuilder);
        }
    }
}
