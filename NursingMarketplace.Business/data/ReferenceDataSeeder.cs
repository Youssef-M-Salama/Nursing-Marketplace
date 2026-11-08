using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Entities;

namespace NursingMarketplace.Business.Data;

/// <summary>
/// Idempotent seeder for the Phase 2 reference data. It fills missing rows only,
/// so it is safe to run on every application start and in tests.
/// </summary>
public static class ReferenceDataSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken = default)
    {
        await SeedGovernoratesAsync(db, cancellationToken);
        await SeedSpecialtiesAsync(db, cancellationToken);
        await SeedServicesAsync(db, cancellationToken);
    }

    private static async Task SeedGovernoratesAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var existing = await db.Governorates
            .Include(g => g.Cities)
            .ToListAsync(cancellationToken);

        var governorates = existing.ToDictionary(
            g => g.NameEn,
            StringComparer.OrdinalIgnoreCase);

        foreach (var seed in ReferenceSeedData.Governorates)
        {
            if (!governorates.TryGetValue(seed.NameEn, out var governorate))
            {
                governorate = new Governorate
                {
                    NameAr = seed.NameAr,
                    NameEn = seed.NameEn,
                    IsActive = true
                };

                db.Governorates.Add(governorate);
                governorates[seed.NameEn] = governorate;
            }

            var cityNames = governorate.Cities
                .Select(c => c.NameEn)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var citySeed in seed.Cities)
            {
                if (cityNames.Contains(citySeed.NameEn))
                {
                    continue;
                }

                governorate.Cities.Add(new City
                {
                    NameAr = citySeed.NameAr,
                    NameEn = citySeed.NameEn,
                    IsActive = true
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedSpecialtiesAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var existing = await db.Specialties
            .ToListAsync(cancellationToken);

        var specialties = existing.ToDictionary(
            s => s.NameEn,
            StringComparer.OrdinalIgnoreCase);

        foreach (var seed in ReferenceSeedData.Specialties)
        {
            if (specialties.ContainsKey(seed.NameEn))
            {
                continue;
            }

            var specialty = new Specialty
            {
                NameAr = seed.NameAr,
                NameEn = seed.NameEn,
                Description = seed.Description,
                IsActive = true
            };

            db.Specialties.Add(specialty);
            specialties[seed.NameEn] = specialty;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedServicesAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var existing = await db.Services
            .Include(s => s.ServiceSpecialties)
            .ThenInclude(ss => ss.Specialty)
            .ToListAsync(cancellationToken);

        var services = existing.ToDictionary(
            s => s.NameEn,
            StringComparer.OrdinalIgnoreCase);

        var specialties = await db.Specialties
            .ToDictionaryAsync(
                s => s.NameEn,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (var seed in ReferenceSeedData.Services)
        {
            if (!services.TryGetValue(seed.NameEn, out var service))
            {
                service = new Service
                {
                    NameAr = seed.NameAr,
                    NameEn = seed.NameEn,
                    IsActive = true
                };

                db.Services.Add(service);
                services[seed.NameEn] = service;
            }

            var linkedSpecialties = service.ServiceSpecialties
                .Select(ss => ss.Specialty.NameEn)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var specialtyName in seed.SpecialtyNames)
            {
                if (linkedSpecialties.Contains(specialtyName)
                    || !specialties.TryGetValue(specialtyName, out var specialty))
                {
                    continue;
                }

                service.ServiceSpecialties.Add(new ServiceSpecialty
                {
                    Service = service,
                    Specialty = specialty
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
