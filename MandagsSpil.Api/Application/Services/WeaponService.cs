using MandagsSpil.Api.Domain.Entities;
using MandagsSpil.Api.Infrastructure.Persistence;
using MandagsSpil.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MandagsSpil.Api.Services;

public sealed class WeaponService(WeaponDbContext dbContext) : IWeaponService
{
    public async Task<IReadOnlyList<WeaponDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Weapons
            .AsNoTracking()
            .OrderBy(weapon => weapon.Nation)
            .ThenBy(weapon => weapon.DisplayOrder)
            .Select(weapon => new WeaponDto(
                weapon.Id,
                weapon.DisplayOrder,
                weapon.Name,
                weapon.Nation,
                weapon.Weight.Weight))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WeaponDto>> GetByNationAsync(
        NationEnum nation,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Weapons
            .AsNoTracking()
            .Where(weapon => weapon.Nation == nation)
            .OrderBy(weapon => weapon.DisplayOrder)
            .Select(weapon => new WeaponDto(
                weapon.Id,
                weapon.DisplayOrder,
                weapon.Name,
                weapon.Nation,
                weapon.Weight.Weight))
            .ToListAsync(cancellationToken);
    }

    public async Task<WeaponDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Weapons
            .AsNoTracking()
            .Where(weapon => weapon.Id == id)
            .Select(weapon => new WeaponDto(
                weapon.Id,
                weapon.DisplayOrder,
                weapon.Name,
                weapon.Nation,
                weapon.Weight.Weight))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<WeaponDto> CreateAsync(
        CreateWeaponRequest request,
        CancellationToken cancellationToken = default)
    {
        var weapon = new Weapon
        {
            DisplayOrder = request.DisplayOrder,
            Name = request.Name.Trim(),
            Nation = request.Nation,
            Weight = new WeaponWeight { Weight = request.Weight }
        };

        dbContext.Weapons.Add(weapon);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToDto(weapon);
    }

    public async Task<bool> UpdateAsync(
        int id,
        UpdateWeaponRequest request,
        CancellationToken cancellationToken = default)
    {
        var weapon = await dbContext.Weapons
            .Include(existing => existing.Weight)
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);

        if (weapon is null)
        {
            return false;
        }

        weapon.DisplayOrder = request.DisplayOrder;
        weapon.Name = request.Name.Trim();
        weapon.Nation = request.Nation;
        weapon.Weight.Weight = request.Weight;

        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> UpdateWeightAsync(
        int id,
        int weight,
        CancellationToken cancellationToken = default)
    {
        var weaponWeight = await dbContext.WeaponWeights
            .FirstOrDefaultAsync(existing => existing.WeaponId == id, cancellationToken);

        if (weaponWeight is null)
        {
            return false;
        }

        weaponWeight.Weight = weight;
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var weapon = await dbContext.Weapons.FindAsync([id], cancellationToken);

        if (weapon is null)
        {
            return false;
        }

        dbContext.Weapons.Remove(weapon);
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> ReplaceNationWeaponsAsync(
        NationEnum nation,
        IReadOnlyList<SaveNationWeaponItem> weapons,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Weapons
            .Include(weapon => weapon.Weight)
            .Where(weapon => weapon.Nation == nation)
            .ToListAsync(cancellationToken);

        var existingById = existing.ToDictionary(weapon => weapon.Id);
        var incomingIds = new HashSet<int>();

        foreach (var weapon in weapons)
        {
            if (weapon.Id is not { } id)
            {
                continue;
            }

            if (!existingById.ContainsKey(id) || !incomingIds.Add(id))
            {
                return false;
            }
        }

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        // Park the current display orders on unique negative values so reordering
        // and replacing weapons cannot trip the (Nation, DisplayOrder) unique index.
        foreach (var weapon in existing)
        {
            weapon.DisplayOrder = -1_000_000 - weapon.Id;
        }

        if (existing.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var removed = existing.Where(weapon => !incomingIds.Contains(weapon.Id)).ToList();
        if (removed.Count > 0)
        {
            dbContext.Weapons.RemoveRange(removed);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        foreach (var weapon in weapons)
        {
            if (weapon.Id is { } id)
            {
                var updated = existingById[id];
                updated.DisplayOrder = weapon.DisplayOrder;
                updated.Name = weapon.Name.Trim();
                updated.Weight.Weight = weapon.Weight;
                continue;
            }

            dbContext.Weapons.Add(new Weapon
            {
                DisplayOrder = weapon.DisplayOrder,
                Name = weapon.Name.Trim(),
                Nation = nation,
                Weight = new WeaponWeight { Weight = weapon.Weight }
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    private static WeaponDto ToDto(Weapon weapon) =>
        new(weapon.Id, weapon.DisplayOrder, weapon.Name, weapon.Nation, weapon.Weight.Weight);
}