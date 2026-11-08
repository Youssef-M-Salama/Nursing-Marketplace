using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Entities;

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
}
