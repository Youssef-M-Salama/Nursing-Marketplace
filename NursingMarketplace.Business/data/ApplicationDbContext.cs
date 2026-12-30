using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    IClock clock)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<Governorate> Governorates => Set<Governorate>();

    public DbSet<City> Cities => Set<City>();

    public DbSet<Specialty> Specialties => Set<Specialty>();

    public DbSet<Service> Services => Set<Service>();

    public DbSet<ServiceSpecialty> ServiceSpecialties => Set<ServiceSpecialty>();

    public DbSet<FileRecord> Files => Set<FileRecord>();

    public DbSet<NurseProfile> NurseProfiles => Set<NurseProfile>();

    public DbSet<NurseDocument> NurseDocuments => Set<NurseDocument>();

    public DbSet<NurseService> NurseServices => Set<NurseService>();

    public DbSet<NurseServiceArea> NurseServiceAreas => Set<NurseServiceArea>();

    public DbSet<NurseRate> NurseRates => Set<NurseRate>();

    public DbSet<NurseAvailability> NurseAvailability => Set<NurseAvailability>();

    public DbSet<PatientProfile> PatientProfiles => Set<PatientProfile>();

    public DbSet<PatientDocument> PatientDocuments => Set<PatientDocument>();

    public DbSet<CareRequest> CareRequests => Set<CareRequest>();

    public DbSet<RequestDocument> RequestDocuments => Set<RequestDocument>();

    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();

    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();

    public DbSet<NurseSubscription> NurseSubscriptions => Set<NurseSubscription>();

    public DbSet<OfferUsage> OfferUsages => Set<OfferUsage>();

    public DbSet<Offer> Offers => Set<Offer>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<PaymentEvent> PaymentEvents => Set<PaymentEvent>();

    public DbSet<Refund> Refunds => Set<Refund>();

    public DbSet<Settlement> Settlements => Set<Settlement>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureApplicationUser(builder);
        ConfigureRefreshToken(builder);
        ConfigureOtpCode(builder);
        ConfigureAuditLog(builder);
        ConfigureGovernorate(builder);
        ConfigureCity(builder);
        ConfigureSpecialty(builder);
        ConfigureService(builder);
        ConfigureServiceSpecialty(builder);
        ConfigureFileRecord(builder);
        ConfigureNurseProfile(builder);
        ConfigureNurseDocument(builder);
        ConfigureNurseService(builder);
        ConfigureNurseServiceArea(builder);
        ConfigureNurseRate(builder);
        ConfigureNurseAvailability(builder);
        ConfigurePatientProfile(builder);
        ConfigurePatientDocument(builder);
        ConfigureCareRequest(builder);
        ConfigureRequestDocument(builder);
        ConfigurePlatformSetting(builder);
        ConfigureSubscriptionPlan(builder);
        ConfigureNurseSubscription(builder);
        ConfigureOfferUsage(builder);
        ConfigureOffer(builder);
        ConfigureBooking(builder);
        ConfigureChatMessage(builder);
        ConfigureNotification(builder);
        ConfigurePayment(builder);
        ConfigurePaymentEvent(builder);
        ConfigureRefund(builder);
        ConfigureSettlement(builder);
    }

    public override int SaveChanges()
    {
        ApplyConventions();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        ApplyConventions();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyConventions()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Added)
            {
                var idProperty = entry.Metadata.FindProperty("Id");

                if (idProperty?.ClrType == typeof(Guid)
                    && idProperty.PropertyInfo is not null)
                {
                    var currentValue = (Guid?)idProperty.PropertyInfo
                        .GetValue(entry.Entity);

                    if (currentValue is null || currentValue == Guid.Empty)
                    {
                        idProperty.PropertyInfo.SetValue(
                            entry.Entity, Guid.CreateVersion7());
                    }
                }
            }

            if (entry is { State: EntityState.Modified, Entity: ApplicationUser user })
            {
                user.UpdatedAt = clock.UtcNow;
            }
        }
    }

    private void ConfigureApplicationUser(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("Users");

            entity.Property(u => u.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(u => u.PhoneNumber)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(u => u.PreferredLanguage)
                .HasMaxLength(5)
                .HasDefaultValue("ar")
                .IsRequired();

            entity.Property(u => u.IsActive)
                .HasDefaultValue(true);

            entity.Property(u => u.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            var emailIndex = entity.HasIndex(u => u.NormalizedEmail)
                .IsUnique();

            if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                emailIndex.HasFilter("\"NormalizedEmail\" IS NOT NULL");
            }
            else if (Database.ProviderName == "Microsoft.EntityFrameworkCore.SqlServer")
            {
                emailIndex.HasFilter("[NormalizedEmail] IS NOT NULL");
            }

            entity.HasIndex(u => u.PhoneNumber)
                .IsUnique();
        });
    }

    private static void ConfigureRefreshToken(ModelBuilder builder)
    {
        builder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");

            entity.HasKey(t => t.Id);

            entity.Property(t => t.TokenHash)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(t => t.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(t => t.TokenHash)
                .IsUnique();

            entity.HasIndex(t => t.UserId);

            entity.HasOne(t => t.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<RefreshToken>()
                .WithMany()
                .HasForeignKey(t => t.ReplacedByTokenId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureOtpCode(ModelBuilder builder)
    {
        builder.Entity<OtpCode>(entity =>
        {
            entity.ToTable("OtpCodes");

            entity.HasKey(o => o.Id);

            entity.Property(o => o.Purpose)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(o => o.CodeHash)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(o => o.Attempts)
                .HasDefaultValue(0);

            entity.Property(o => o.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(o => new
            {
                o.UserId,
                o.Purpose,
                o.ExpiresAt
            });

            entity.HasOne(o => o.User)
                .WithMany(u => u.OtpCodes)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureAuditLog(ModelBuilder builder)
    {
        builder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");

            entity.HasKey(a => a.Id);

            entity.Property(a => a.Action)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(a => a.EntityType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(a => a.IpAddress)
                .HasMaxLength(45);

            entity.Property(a => a.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(a => a.ActorUserId);

            entity.HasIndex(a => a.CreatedAt);

            entity.HasIndex(a => new { a.EntityType, a.EntityId });

            entity.HasOne(a => a.ActorUser)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(a => a.ActorUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureGovernorate(ModelBuilder builder)
    {
        builder.Entity<Governorate>(entity =>
        {
            entity.ToTable("Governorates");

            entity.HasKey(g => g.Id);

            entity.Property(g => g.NameAr)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(g => g.NameEn)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(g => g.IsActive)
                .HasDefaultValue(true);

            entity.Property(g => g.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(g => g.NameEn)
                .IsUnique();
        });
    }

    private static void ConfigureCity(ModelBuilder builder)
    {
        builder.Entity<City>(entity =>
        {
            entity.ToTable("Cities");

            entity.HasKey(c => c.Id);

            entity.Property(c => c.NameAr)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(c => c.NameEn)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(c => c.IsActive)
                .HasDefaultValue(true);

            entity.Property(c => c.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(c => new { c.GovernorateId, c.NameEn })
                .IsUnique();

            entity.HasOne(c => c.Governorate)
                .WithMany(g => g.Cities)
                .HasForeignKey(c => c.GovernorateId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureSpecialty(ModelBuilder builder)
    {
        builder.Entity<Specialty>(entity =>
        {
            entity.ToTable("Specialties");

            entity.HasKey(s => s.Id);

            entity.Property(s => s.NameAr)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(s => s.NameEn)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(s => s.Description)
                .HasMaxLength(500);

            entity.Property(s => s.IsActive)
                .HasDefaultValue(true);

            entity.Property(s => s.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(s => s.NameEn)
                .IsUnique();
        });
    }

    private static void ConfigureService(ModelBuilder builder)
    {
        builder.Entity<Service>(entity =>
        {
            entity.ToTable("Services");

            entity.HasKey(s => s.Id);

            entity.Property(s => s.NameAr)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(s => s.NameEn)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(s => s.IsActive)
                .HasDefaultValue(true);

            entity.Property(s => s.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(s => s.NameEn)
                .IsUnique();
        });
    }

    private static void ConfigureServiceSpecialty(ModelBuilder builder)
    {
        builder.Entity<ServiceSpecialty>(entity =>
        {
            entity.ToTable("ServiceSpecialties");

            entity.HasKey(ss => new { ss.ServiceId, ss.SpecialtyId });

            entity.HasOne(ss => ss.Service)
                .WithMany(s => s.ServiceSpecialties)
                .HasForeignKey(ss => ss.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ss => ss.Specialty)
                .WithMany(s => s.ServiceSpecialties)
                .HasForeignKey(ss => ss.SpecialtyId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureFileRecord(ModelBuilder builder)
    {
        builder.Entity<FileRecord>(entity =>
        {
            entity.ToTable("Files");

            entity.HasKey(f => f.Id);

            entity.Property(f => f.Purpose)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(f => f.FileName)
                .HasMaxLength(260)
                .IsRequired();

            entity.Property(f => f.ContentType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(f => f.StorageKey)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(f => f.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(f => f.OwnerUserId);

            entity.HasOne(f => f.OwnerUser)
                .WithMany()
                .HasForeignKey(f => f.OwnerUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureNurseProfile(ModelBuilder builder)
    {
        builder.Entity<NurseProfile>(entity =>
        {
            entity.ToTable("NurseProfiles");

            entity.HasKey(p => p.Id);

            entity.Property(p => p.Gender)
                .HasConversion<string>()
                .HasMaxLength(10)
                .IsRequired();

            entity.Property(p => p.Education)
                .HasMaxLength(500);

            entity.Property(p => p.Bio)
                .HasMaxLength(2000);

            entity.Property(p => p.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(NurseStatus.Draft)
                .IsRequired();

            entity.Property(p => p.RejectionReason)
                .HasMaxLength(1000);

            entity.Property(p => p.SuspensionReason)
                .HasMaxLength(1000);

            entity.Property(p => p.AverageRating)
                .HasPrecision(3, 2)
                .HasDefaultValue(0m);

            entity.Property(p => p.RatingCount)
                .HasDefaultValue(0);

            entity.Property(p => p.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(p => p.UserId)
                .IsUnique();

            entity.HasIndex(p => new { p.Status, p.GovernorateId, p.SpecialtyId });

            entity.HasOne(p => p.User)
                .WithOne()
                .HasForeignKey<NurseProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(p => p.Specialty)
                .WithMany()
                .HasForeignKey(p => p.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.Governorate)
                .WithMany()
                .HasForeignKey(p => p.GovernorateId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.ProfilePictureFile)
                .WithMany()
                .HasForeignKey(p => p.ProfilePictureFileId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(p => p.ReviewedByUser)
                .WithMany()
                .HasForeignKey(p => p.ReviewedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureNurseDocument(ModelBuilder builder)
    {
        builder.Entity<NurseDocument>(entity =>
        {
            entity.ToTable("NurseDocuments");

            entity.HasKey(d => d.Id);

            entity.Property(d => d.Type)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(d => d.Title)
                .HasMaxLength(200);

            entity.Property(d => d.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(d => d.NurseProfileId);

            entity.HasOne(d => d.NurseProfile)
                .WithMany(p => p.Documents)
                .HasForeignKey(d => d.NurseProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.File)
                .WithMany()
                .HasForeignKey(d => d.FileId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureNurseService(ModelBuilder builder)
    {
        builder.Entity<NurseService>(entity =>
        {
            entity.ToTable("NurseServices");

            entity.HasKey(ns => new { ns.NurseProfileId, ns.ServiceId });

            entity.HasOne(ns => ns.NurseProfile)
                .WithMany(p => p.Services)
                .HasForeignKey(ns => ns.NurseProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ns => ns.Service)
                .WithMany()
                .HasForeignKey(ns => ns.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureNurseServiceArea(ModelBuilder builder)
    {
        builder.Entity<NurseServiceArea>(entity =>
        {
            entity.ToTable("NurseServiceAreas");

            entity.HasKey(area => new { area.NurseProfileId, area.CityId });

            entity.HasOne(area => area.NurseProfile)
                .WithMany(p => p.ServiceAreas)
                .HasForeignKey(area => area.NurseProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(area => area.City)
                .WithMany()
                .HasForeignKey(area => area.CityId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureNurseRate(ModelBuilder builder)
    {
        builder.Entity<NurseRate>(entity =>
        {
            entity.ToTable("NurseRates");

            entity.HasKey(r => r.Id);

            entity.Property(r => r.ServiceType)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(r => r.PricingUnit)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(r => r.Price)
                .HasPrecision(12, 2);

            entity.HasIndex(r => new
                {
                    r.NurseProfileId,
                    r.ServiceType,
                    r.PricingUnit
                })
                .IsUnique();

            entity.HasOne(r => r.NurseProfile)
                .WithMany(p => p.Rates)
                .HasForeignKey(r => r.NurseProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureNurseAvailability(ModelBuilder builder)
    {
        builder.Entity<NurseAvailability>(entity =>
        {
            entity.ToTable("NurseAvailability");

            entity.HasKey(a => a.Id);

            entity.HasIndex(a => a.NurseProfileId);

            entity.HasOne(a => a.NurseProfile)
                .WithMany(p => p.Availability)
                .HasForeignKey(a => a.NurseProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigurePatientProfile(ModelBuilder builder)
    {
        builder.Entity<PatientProfile>(entity =>
        {
            entity.ToTable("PatientProfiles");

            entity.HasKey(p => p.Id);

            entity.Property(p => p.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(p => p.Gender)
                .HasConversion<string>()
                .HasMaxLength(10)
                .IsRequired();

            entity.Property(p => p.Relation)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(p => p.CareNotes)
                .HasColumnType("text");

            entity.Property(p => p.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(p => new { p.ClientUserId, p.IsArchived });

            entity.HasOne(p => p.ClientUser)
                .WithMany()
                .HasForeignKey(p => p.ClientUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigurePatientDocument(ModelBuilder builder)
    {
        builder.Entity<PatientDocument>(entity =>
        {
            entity.ToTable("PatientDocuments");

            entity.HasKey(d => d.Id);

            entity.Property(d => d.Title)
                .HasMaxLength(200);

            entity.Property(d => d.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(d => d.PatientProfileId);

            entity.HasIndex(d => d.FileId);

            entity.HasOne(d => d.PatientProfile)
                .WithMany(p => p.Documents)
                .HasForeignKey(d => d.PatientProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.File)
                .WithMany()
                .HasForeignKey(d => d.FileId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private void ConfigureCareRequest(ModelBuilder builder)
    {
        builder.Entity<CareRequest>(entity =>
        {
            entity.ToTable("CareRequests");

            entity.HasKey(r => r.Id);

            entity.Property(r => r.PatientGender)
                .HasConversion<string>()
                .HasMaxLength(10)
                .IsRequired();

            entity.Property(r => r.ServiceType)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(r => r.RequiredQualifications)
                .HasMaxLength(1000);

            entity.Property(r => r.AddressLine)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(r => r.Latitude)
                .HasPrecision(9, 6);

            entity.Property(r => r.Longitude)
                .HasPrecision(9, 6);

            entity.Property(r => r.ScheduleNotes)
                .HasMaxLength(1000);

            entity.Property(r => r.Budget)
                .HasPrecision(12, 2);

            entity.Property(r => r.Instructions)
                .HasMaxLength(2000);

            entity.Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(RequestStatus.Open)
                .IsRequired();

            entity.Property(r => r.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                entity.Property(r => r.RowVersion)
                    .IsRowVersion();
            }

            entity.HasIndex(r => new
            {
                r.Status,
                r.GovernorateId,
                r.CityId,
                r.StartAt
            });

            entity.HasIndex(r => new { r.ClientUserId, r.Status });

            entity.HasIndex(r => new { r.PatientGender, r.SpecialtyId });

            entity.HasOne(r => r.ClientUser)
                .WithMany()
                .HasForeignKey(r => r.ClientUserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.PatientProfile)
                .WithMany()
                .HasForeignKey(r => r.PatientProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Specialty)
                .WithMany()
                .HasForeignKey(r => r.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Service)
                .WithMany()
                .HasForeignKey(r => r.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Governorate)
                .WithMany()
                .HasForeignKey(r => r.GovernorateId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.City)
                .WithMany()
                .HasForeignKey(r => r.CityId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureRequestDocument(ModelBuilder builder)
    {
        builder.Entity<RequestDocument>(entity =>
        {
            entity.ToTable("RequestDocuments");

            entity.HasKey(d => new { d.RequestId, d.FileId });

            entity.Property(d => d.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(d => d.FileId);

            entity.HasOne(d => d.Request)
                .WithMany(r => r.Documents)
                .HasForeignKey(d => d.RequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.File)
                .WithMany()
                .HasForeignKey(d => d.FileId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurePlatformSetting(ModelBuilder builder)
    {
        builder.Entity<PlatformSetting>(entity =>
        {
            entity.ToTable("PlatformSettings");

            entity.HasKey(s => s.Key);

            entity.Property(s => s.Key)
                .HasMaxLength(100);

            entity.Property(s => s.Value)
                .HasMaxLength(500)
                .IsRequired();
        });
    }

    private static void ConfigureSubscriptionPlan(ModelBuilder builder)
    {
        builder.Entity<SubscriptionPlan>(entity =>
        {
            entity.ToTable("SubscriptionPlans");

            entity.HasKey(p => p.Id);

            entity.Property(p => p.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(p => p.Price)
                .HasPrecision(12, 2);

            entity.Property(p => p.QuotaPeriod)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(p => p.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(p => p.IsActive);
        });
    }

    private void ConfigureNurseSubscription(ModelBuilder builder)
    {
        builder.Entity<NurseSubscription>(entity =>
        {
            entity.ToTable("NurseSubscriptions");

            entity.HasKey(s => s.Id);

            entity.Property(s => s.PlanName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(s => s.Price)
                .HasPrecision(12, 2);

            entity.Property(s => s.QuotaPeriod)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(s => s.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(s => s.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                entity.Property(s => s.RowVersion)
                    .IsRowVersion();
            }

            entity.HasIndex(s => new { s.NurseProfileId, s.Status });

            entity.HasIndex(s => new { s.NurseProfileId, s.StartsAt });

            entity.HasOne(s => s.NurseProfile)
                .WithMany(p => p.Subscriptions)
                .HasForeignKey(s => s.NurseProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.Plan)
                .WithMany(p => p.Subscriptions)
                .HasForeignKey(s => s.PlanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.GrantedByUser)
                .WithMany()
                .HasForeignKey(s => s.GrantedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureOfferUsage(ModelBuilder builder)
    {
        builder.Entity<OfferUsage>(entity =>
        {
            entity.ToTable("OfferUsage");

            entity.HasKey(u => u.Id);

            entity.Property(u => u.PeriodKey)
                .HasMaxLength(10)
                .IsRequired();

            entity.HasIndex(u => new { u.NurseProfileId, u.PeriodKey });

            entity.HasIndex(u => u.NurseSubscriptionId);

            entity.HasOne(u => u.NurseSubscription)
                .WithMany(s => s.Usages)
                .HasForeignKey(u => u.NurseSubscriptionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(u => u.NurseProfile)
                .WithMany(p => p.OfferUsages)
                .HasForeignKey(u => u.NurseProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(u => u.Offer)
                .WithOne(o => o.OfferUsage)
                .HasForeignKey<OfferUsage>(u => u.OfferId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private void ConfigureOffer(ModelBuilder builder)
    {
        builder.Entity<Offer>(entity =>
        {
            entity.ToTable("Offers");

            entity.HasKey(o => o.Id);

            entity.Property(o => o.Price)
                .HasPrecision(12, 2);

            entity.Property(o => o.PricingUnit)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(o => o.AvailabilityNote)
                .HasMaxLength(500);

            entity.Property(o => o.Intro)
                .HasMaxLength(1000);

            entity.Property(o => o.Notes)
                .HasMaxLength(1000);

            entity.Property(o => o.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(OfferStatus.Active)
                .IsRequired();

            entity.Property(o => o.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                entity.Property(o => o.RowVersion)
                    .IsRowVersion();
            }

            entity.HasIndex(o => new { o.CareRequestId, o.NurseProfileId })
                .IsUnique()
                .HasFilter("\"Status\" = 'Active'");

            entity.HasIndex(o => new { o.CareRequestId, o.Status });

            entity.HasIndex(o => new { o.NurseProfileId, o.Status });

            entity.HasOne(o => o.CareRequest)
                .WithMany(r => r.Offers)
                .HasForeignKey(o => o.CareRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(o => o.NurseProfile)
                .WithMany(p => p.Offers)
                .HasForeignKey(o => o.NurseProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private void ConfigureBooking(ModelBuilder builder)
    {
        builder.Entity<Booking>(entity =>
        {
            entity.ToTable(
                "Bookings",
                table => table.HasCheckConstraint(
                    "CK_Bookings_Dates",
                    "\"EndAt\" > \"StartAt\""));

            entity.HasKey(b => b.Id);

            entity.Property(b => b.ServiceType)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(b => b.Price)
                .HasPrecision(12, 2);

            entity.Property(b => b.PricingUnit)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(b => b.AddressLine)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(b => b.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(BookingStatus.Confirmed)
                .IsRequired();

            entity.Property(b => b.CancelReason)
                .HasMaxLength(1000);

            entity.Property(b => b.IsFlaggedForReview)
                .HasDefaultValue(false);

            entity.Property(b => b.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                entity.Property(b => b.RowVersion)
                    .IsRowVersion();
            }

            entity.HasIndex(b => b.CareRequestId)
                .IsUnique();

            entity.HasIndex(b => b.OfferId)
                .IsUnique();

            entity.HasIndex(b => new
            {
                b.NurseProfileId,
                b.StartAt,
                b.EndAt
            });

            entity.HasIndex(b => new { b.ClientUserId, b.Status });

            entity.HasOne(b => b.CareRequest)
                .WithOne()
                .HasForeignKey<Booking>(b => b.CareRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.Offer)
                .WithOne()
                .HasForeignKey<Booking>(b => b.OfferId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.ClientUser)
                .WithMany()
                .HasForeignKey(b => b.ClientUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.NurseProfile)
                .WithMany()
                .HasForeignKey(b => b.NurseProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.PatientProfile)
                .WithMany()
                .HasForeignKey(b => b.PatientProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.City)
                .WithMany()
                .HasForeignKey(b => b.CityId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.CancelledByUser)
                .WithMany()
                .HasForeignKey(b => b.CancelledByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureChatMessage(ModelBuilder builder)
    {
        builder.Entity<ChatMessage>(entity =>
        {
            entity.ToTable("ChatMessages");

            entity.HasKey(m => m.Id);

            entity.Property(m => m.Body)
                .HasMaxLength(2000);

            entity.HasIndex(m => new { m.BookingId, m.SentAt });

            entity.HasIndex(m => m.SenderUserId);

            entity.HasIndex(m => m.FileId);

            entity.HasOne(m => m.Booking)
                .WithMany()
                .HasForeignKey(m => m.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(m => m.SenderUser)
                .WithMany()
                .HasForeignKey(m => m.SenderUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.File)
                .WithMany()
                .HasForeignKey(m => m.FileId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureNotification(ModelBuilder builder)
    {
        builder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");

            entity.HasKey(n => n.Id);

            entity.Property(n => n.Type)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(n => n.TitleAr)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(n => n.TitleEn)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(n => n.BodyAr)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(n => n.BodyEn)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(n => n.DataJson)
                .HasColumnType("text");

            entity.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });

            entity.HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigurePayment(ModelBuilder builder)
    {
        builder.Entity<Payment>(entity =>
        {
            entity.ToTable(
                "Payments",
                table => table.HasCheckConstraint(
                    "CK_Payments_Target",
                    "(\"BookingId\" IS NOT NULL AND \"NurseSubscriptionId\" IS NULL AND \"Purpose\" = 'Booking') OR (\"BookingId\" IS NULL AND \"NurseSubscriptionId\" IS NOT NULL AND \"Purpose\" = 'Subscription')"));

            entity.HasKey(p => p.Id);

            entity.Property(p => p.Purpose)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(p => p.Amount)
                .HasPrecision(12, 2);

            entity.Property(p => p.Currency)
                .HasMaxLength(3)
                .HasDefaultValue("EGP")
                .IsRequired();

            entity.Property(p => p.Provider)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(p => p.ProviderReference)
                .HasMaxLength(200);

            entity.Property(p => p.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(PaymentStatus.Pending)
                .IsRequired();

            entity.Property(p => p.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(p => new { p.Provider, p.ProviderReference })
                .IsUnique();

            entity.HasIndex(p => new { p.PayerUserId, p.CreatedAt });

            entity.HasIndex(p => p.BookingId);

            entity.HasIndex(p => p.NurseSubscriptionId);

            entity.HasOne(p => p.Booking)
                .WithMany()
                .HasForeignKey(p => p.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.NurseSubscription)
                .WithMany()
                .HasForeignKey(p => p.NurseSubscriptionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.PayerUser)
                .WithMany()
                .HasForeignKey(p => p.PayerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurePaymentEvent(ModelBuilder builder)
    {
        builder.Entity<PaymentEvent>(entity =>
        {
            entity.ToTable("PaymentEvents");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Provider)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.ProviderEventId)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Payload)
                .HasColumnType("text")
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => new { e.Provider, e.ProviderEventId })
                .IsUnique();

            entity.HasIndex(e => e.PaymentId);

            entity.HasOne(e => e.Payment)
                .WithMany(p => p.Events)
                .HasForeignKey(e => e.PaymentId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureRefund(ModelBuilder builder)
    {
        builder.Entity<Refund>(entity =>
        {
            entity.ToTable("Refunds");

            entity.HasKey(r => r.Id);

            entity.Property(r => r.Amount)
                .HasPrecision(12, 2);

            entity.Property(r => r.Reason)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(RefundStatus.Pending)
                .IsRequired();

            entity.Property(r => r.ProviderReference)
                .HasMaxLength(200);

            entity.Property(r => r.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(r => r.PaymentId);

            entity.HasOne(r => r.Payment)
                .WithMany(p => p.Refunds)
                .HasForeignKey(r => r.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.CreatedByUser)
                .WithMany()
                .HasForeignKey(r => r.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureSettlement(ModelBuilder builder)
    {
        builder.Entity<Settlement>(entity =>
        {
            entity.ToTable("Settlements");

            entity.HasKey(s => s.Id);

            entity.Property(s => s.GrossAmount)
                .HasPrecision(12, 2);

            entity.Property(s => s.CommissionPercent)
                .HasPrecision(5, 2);

            entity.Property(s => s.CommissionAmount)
                .HasPrecision(12, 2);

            entity.Property(s => s.NetAmount)
                .HasPrecision(12, 2);

            entity.Property(s => s.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(SettlementStatus.Pending)
                .IsRequired();

            entity.Property(s => s.PayoutReference)
                .HasMaxLength(200);

            entity.Property(s => s.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(s => s.BookingId)
                .IsUnique();

            entity.HasIndex(s => s.NurseProfileId);

            entity.HasIndex(s => s.Status);

            entity.HasOne(s => s.Booking)
                .WithOne()
                .HasForeignKey<Settlement>(s => s.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.NurseProfile)
                .WithMany()
                .HasForeignKey(s => s.NurseProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
