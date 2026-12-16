using Microsoft.EntityFrameworkCore;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Persistence.Entities;
using VRAcademy.Api.Services;

namespace VRAcademy.Api.Persistence;

public sealed class TrainingDbContext : DbContext
{
    public TrainingDbContext(DbContextOptions<TrainingDbContext> options)
        : base(options)
    {
    }

    public DbSet<AuthSessionEntity> AuthSessions => Set<AuthSessionEntity>();
    public DbSet<TrainingAttempt> TrainingAttempts => Set<TrainingAttempt>();
    public DbSet<PracticalAssessment> PracticalAssessments => Set<PracticalAssessment>();
    public DbSet<JobRole> JobRoles => Set<JobRole>();
    public DbSet<TrainingCampaign> TrainingCampaigns => Set<TrainingCampaign>();
    public DbSet<CampaignEnrollment> CampaignEnrollments => Set<CampaignEnrollment>();
    public DbSet<WorkerPosition> WorkerPositions => Set<WorkerPosition>();
    public DbSet<AdminActivity> AdminActivities => Set<AdminActivity>();
    public DbSet<ReminderDeliveryEntity> ReminderDeliveries => Set<ReminderDeliveryEntity>();
    public DbSet<DemoRequestEntity> DemoRequests => Set<DemoRequestEntity>();

    public DbSet<CertificateEntity> Certificates => Set<CertificateEntity>();

    public DbSet<CompanyEntity> Companies => Set<CompanyEntity>();

    public DbSet<CourseEntity> Courses => Set<CourseEntity>();

    public DbSet<CourseScenarioEntity> CourseScenarios => Set<CourseScenarioEntity>();

    public DbSet<EnrollmentEntity> Enrollments => Set<EnrollmentEntity>();

    public DbSet<TrainingScenarioEntity> Scenarios => Set<TrainingScenarioEntity>();

    public DbSet<UserEntity> Users => Set<UserEntity>();

    public DbSet<WorkerEntity> Workers => Set<WorkerEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureCompanies(modelBuilder);
        ConfigureUsers(modelBuilder);
        ConfigureAuthSessions(modelBuilder);
        ConfigureScenarios(modelBuilder);
        ConfigureCourses(modelBuilder);
        ConfigureCourseScenarios(modelBuilder);
        ConfigureWorkers(modelBuilder);
        ConfigureEnrollments(modelBuilder);
        ConfigureCertificates(modelBuilder);
        modelBuilder.Entity<ReminderDeliveryEntity>(e =>
        {
            e.ToTable("ReminderDeliveries");
            e.HasKey(r => new { r.SendDate, r.WorkerId });
            e.Property(r => r.Status).HasMaxLength(16);
            e.HasOne<WorkerEntity>().WithMany().HasForeignKey(r => r.WorkerId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<TrainingCampaign>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(120);
            e.Property(c => c.Currency).HasMaxLength(3);
            e.HasOne<CompanyEntity>().WithMany().HasForeignKey(c => c.CompanyId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(c => new { c.CompanyId, c.CreatedAt });
        });
        modelBuilder.Entity<CampaignEnrollment>(e =>
        {
            e.HasKey(x => new { x.CampaignId, x.EnrollmentId });
            e.HasOne<TrainingCampaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<EnrollmentEntity>().WithMany().HasForeignKey(x => x.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<JobRole>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasOne<CompanyEntity>().WithMany().HasForeignKey(r => r.CompanyId).OnDelete(DeleteBehavior.Cascade);
            e.Property(r => r.Name).HasMaxLength(100);
            e.Property(r => r.NormalizedName).HasMaxLength(150);
            e.HasIndex(r => new { r.CompanyId, r.NormalizedName }).IsUnique();
            e.Property(r => r.Revision).IsConcurrencyToken();
        });
        modelBuilder.Entity<WorkerPosition>(e =>
        {
            e.HasKey(p => p.WorkerId);
            e.HasOne<WorkerEntity>().WithOne().HasForeignKey<WorkerPosition>(p => p.WorkerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<JobRole>().WithMany().HasForeignKey(p => p.JobRoleId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(p => p.CompanyId);
            e.Property(p => p.Location).HasMaxLength(100);
            e.Property(p => p.Revision).IsConcurrencyToken();
        });
        modelBuilder.Entity<PracticalAssessment>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasOne<EnrollmentEntity>().WithMany().HasForeignKey(a => a.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
            e.Property(a => a.ExamId).HasMaxLength(80);
            e.Property(a => a.Location).HasMaxLength(160);
            e.Property(a => a.FormVersion).HasMaxLength(60);
            e.Property(a => a.Notes).HasMaxLength(1500);
            e.Property(a => a.ClosedAt).IsConcurrencyToken();
            e.HasIndex(a => new { a.CompanyId, a.WorkerId });
            e.HasIndex(a => new { a.CompanyId, a.AssessorId, a.ClosedAt });
            e.HasIndex(a => new { a.EnrollmentId, a.ExamId, a.Sequence }).IsUnique();
        });

        modelBuilder.Entity<TrainingAttempt>(e =>
        {
            e.HasKey(a => new { a.EnrollmentId, a.ExamId });
            e.Property(a => a.ExamId).HasMaxLength(80);
            e.Property(a => a.Status).HasMaxLength(24);
            e.HasOne<EnrollmentEntity>().WithMany().HasForeignKey(a => a.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<AdminActivity>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.ActorEmail).HasMaxLength(254);
            e.Property(a => a.Action).HasMaxLength(64);
            e.HasIndex(a => new { a.CompanyId, a.OccurredAt });
        });
        SeedCatalog(modelBuilder);
    }

    private static void ConfigureCompanies(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CompanyEntity>(entity =>
        {
            entity.ToTable("Companies");
            entity.HasKey(company => company.Id);
            entity.Property(company => company.Name).HasMaxLength(200).IsRequired();
            entity.Property(company => company.ReminderLanguage).HasMaxLength(2).HasDefaultValue("en");
            entity.Property(company => company.SubscriptionLevel).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.HasIndex(company => company.Name).IsUnique();
        });
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Email).HasMaxLength(254).IsRequired();
            entity.Property(user => user.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(user => user.LastName).HasMaxLength(100).IsRequired();
            entity.Property(user => user.Role).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(128).IsRequired();
            entity.Property(user => user.PasswordSalt).HasMaxLength(64).IsRequired();
            entity.Property(user => user.InvitationExpiresAt).IsConcurrencyToken();
            entity.HasIndex(user => user.Email).IsUnique();
            entity.HasOne(user => user.Company)
                .WithMany(company => company.Users)
                .HasForeignKey(user => user.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureAuthSessions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuthSessionEntity>(entity =>
        {
            entity.ToTable("AuthSessions");
            entity.HasKey(session => session.AccessToken);
            entity.Property(session => session.AccessToken).HasMaxLength(200).IsRequired();
            entity.HasOne(session => session.User)
                .WithMany(user => user.Sessions)
                .HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureScenarios(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TrainingScenarioEntity>(entity =>
        {
            entity.ToTable("TrainingScenarios");
            entity.HasKey(scenario => scenario.Id);
            entity.Property(scenario => scenario.Code).HasMaxLength(80).IsRequired();
            entity.Property(scenario => scenario.NameSr).HasMaxLength(180).IsRequired();
            entity.Property(scenario => scenario.NameEn).HasMaxLength(180).IsRequired();
            entity.Property(scenario => scenario.DescriptionSr).HasMaxLength(1000).IsRequired();
            entity.Property(scenario => scenario.DescriptionEn).HasMaxLength(1000).IsRequired();
            entity.Property(scenario => scenario.RiskCategory).HasMaxLength(120).IsRequired();
            entity.HasIndex(scenario => scenario.Code).IsUnique();
        });
    }

    private static void ConfigureCourses(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CourseEntity>(entity =>
        {
            entity.ToTable("Courses");
            entity.HasKey(course => course.Id);
            entity.Property(course => course.Code).HasMaxLength(80).IsRequired();
            entity.Property(course => course.NameSr).HasMaxLength(180).IsRequired();
            entity.Property(course => course.NameEn).HasMaxLength(180).IsRequired();
            entity.Property(course => course.DescriptionSr).HasMaxLength(1000).IsRequired();
            entity.Property(course => course.DescriptionEn).HasMaxLength(1000).IsRequired();
            entity.HasIndex(course => course.Code).IsUnique();
        });
    }

    private static void ConfigureCourseScenarios(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CourseScenarioEntity>(entity =>
        {
            entity.ToTable("CourseScenarios");
            entity.HasKey(courseScenario => new { courseScenario.CourseId, courseScenario.ScenarioId });
            entity.HasOne(courseScenario => courseScenario.Course)
                .WithMany(course => course.CourseScenarios)
                .HasForeignKey(courseScenario => courseScenario.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(courseScenario => courseScenario.Scenario)
                .WithMany(scenario => scenario.CourseScenarios)
                .HasForeignKey(courseScenario => courseScenario.ScenarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureWorkers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkerEntity>(entity =>
        {
            entity.ToTable("Workers");
            entity.HasKey(worker => worker.Id);
            entity.Property(worker => worker.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(worker => worker.LastName).HasMaxLength(100).IsRequired();
            entity.Property(worker => worker.Email).HasMaxLength(200).IsRequired();
            entity.Property(worker => worker.EmployeeNumber).HasMaxLength(80).IsRequired();
            entity.Property(worker => worker.Department).HasMaxLength(160).IsRequired();
            entity.HasIndex(worker => new { worker.CompanyId, worker.EmployeeNumber }).IsUnique();
            entity.HasOne(worker => worker.Company)
                .WithMany(company => company.Workers)
                .HasForeignKey(worker => worker.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureEnrollments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EnrollmentEntity>(entity =>
        {
            entity.ToTable("Enrollments");
            entity.HasKey(enrollment => enrollment.Id);
            entity.Property(enrollment => enrollment.ExamId).HasMaxLength(80).IsConcurrencyToken();
            entity.Property(enrollment => enrollment.Status).HasConversion<string>().HasMaxLength(40).IsRequired().IsConcurrencyToken();
            entity.Property(enrollment => enrollment.BillingStatus).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(enrollment => enrollment.PriceCents).HasDefaultValue(2999).IsRequired();
            entity.Property(enrollment => enrollment.StripeCheckoutSessionId).HasMaxLength(255);
            entity.Property(enrollment => enrollment.StripeCheckoutUrl).HasMaxLength(2048);
            entity.Property(enrollment => enrollment.StripePaymentIntentId).HasMaxLength(255);
            entity.Property(enrollment => enrollment.DueAt);
            entity.HasIndex(enrollment => enrollment.StripeCheckoutSessionId);
            entity.HasOne(enrollment => enrollment.Worker)
                .WithMany(worker => worker.Enrollments)
                .HasForeignKey(enrollment => enrollment.WorkerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(enrollment => enrollment.Course)
                .WithMany()
                .HasForeignKey(enrollment => enrollment.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureCertificates(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CertificateEntity>(entity =>
        {
            entity.ToTable("Certificates");
            entity.HasKey(certificate => certificate.Id);
            entity.Property(certificate => certificate.CertificateNumber).HasMaxLength(80).IsRequired();
            entity.Property(certificate => certificate.Status).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.HasIndex(certificate => certificate.CertificateNumber).IsUnique();
            entity.HasOne(certificate => certificate.Worker)
                .WithMany(worker => worker.Certificates)
                .HasForeignKey(certificate => certificate.WorkerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(certificate => certificate.Course)
                .WithMany()
                .HasForeignKey(certificate => certificate.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void SeedCatalog(ModelBuilder modelBuilder)
    {
        var scenarios = SeedData.CreateScenarios();
        var courses = SeedData.CreateCourses(scenarios);

        modelBuilder.Entity<TrainingScenarioEntity>().HasData(scenarios.Select(scenario => new TrainingScenarioEntity
        {
            Id = scenario.Id,
            Code = scenario.Code,
            NameSr = scenario.NameSr,
            NameEn = scenario.NameEn,
            DescriptionSr = scenario.DescriptionSr,
            DescriptionEn = scenario.DescriptionEn,
            RiskCategory = scenario.RiskCategory,
            EstimatedMinutes = scenario.EstimatedMinutes
        }));

        modelBuilder.Entity<CourseEntity>().HasData(courses.Select(course => new CourseEntity
        {
            Id = course.Id,
            Code = course.Code,
            NameSr = course.NameSr,
            NameEn = course.NameEn,
            DescriptionSr = course.DescriptionSr,
            DescriptionEn = course.DescriptionEn,
            ValidityMonths = course.ValidityMonths,
            PassScore = course.PassScore
        }));

        modelBuilder.Entity<CourseScenarioEntity>().HasData(courses.SelectMany(course =>
            course.ScenarioIds.Select(scenarioId => new CourseScenarioEntity
            {
                CourseId = course.Id,
                ScenarioId = scenarioId
            })));
    }
}
