using MandagsSpil.Api.Infrastructure.Persistence;
using MandagsSpil.Api.Services;
using MandagsSpil.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MandagsSpil.Api.Tests;

public class WeaponServiceTests
{
    [Test]
    public async Task CreateReadUpdateDelete_WeaponWithWeight()
    {
        await using var dbContext = CreateDbContext();
        var service = new WeaponService(dbContext);

        var created = await service.CreateAsync(new CreateWeaponRequest(
            DisplayOrder: 1,
            Name: "M1 Garand",
            Nation: NationEnum.USA,
            Weight: 3));

        Assert.That(created.Id, Is.GreaterThan(0));
        Assert.That(created.Weight, Is.EqualTo(3));

        var byNation = await service.GetByNationAsync(NationEnum.USA);
        Assert.That(byNation, Has.Count.EqualTo(1));
        Assert.That(byNation[0].Name, Is.EqualTo("M1 Garand"));

        var updated = await service.UpdateAsync(created.Id, new UpdateWeaponRequest(
            DisplayOrder: 2,
            Name: "M1 Carbine",
            Nation: NationEnum.USA,
            Weight: 5));

        Assert.That(updated, Is.True);

        var fetched = await service.GetByIdAsync(created.Id);
        Assert.That(fetched, Is.Not.Null);
        Assert.That(fetched!.DisplayOrder, Is.EqualTo(2));
        Assert.That(fetched.Name, Is.EqualTo("M1 Carbine"));
        Assert.That(fetched.Weight, Is.EqualTo(5));

        var deleted = await service.DeleteAsync(created.Id);

        Assert.That(deleted, Is.True);
        Assert.That(await service.GetByIdAsync(created.Id), Is.Null);
        Assert.That(await dbContext.WeaponWeights.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task UpdateWeight_ChangesOnlyWeight()
    {
        await using var dbContext = CreateDbContext();
        var service = new WeaponService(dbContext);

        var created = await service.CreateAsync(new CreateWeaponRequest(
            DisplayOrder: 1,
            Name: "M1 Garand",
            Nation: NationEnum.USA,
            Weight: 3));

        var updated = await service.UpdateWeightAsync(created.Id, 9);

        Assert.That(updated, Is.True);

        var fetched = await service.GetByIdAsync(created.Id);
        Assert.That(fetched, Is.Not.Null);
        Assert.That(fetched!.Weight, Is.EqualTo(9));
        Assert.That(fetched.DisplayOrder, Is.EqualTo(1));
        Assert.That(fetched.Name, Is.EqualTo("M1 Garand"));
        Assert.That(fetched.Nation, Is.EqualTo(NationEnum.USA));
    }

    [Test]
    public async Task UpdateWeight_ReturnsFalseForUnknownWeapon()
    {
        await using var dbContext = CreateDbContext();
        var service = new WeaponService(dbContext);

        var updated = await service.UpdateWeightAsync(999, 5);

        Assert.That(updated, Is.False);
    }

    [Test]
    public async Task GetByNation_ReturnsOnlyMatchingWeapons()
    {
        await using var dbContext = CreateDbContext();
        var service = new WeaponService(dbContext);

        await service.CreateAsync(new CreateWeaponRequest(1, "M1 Garand", NationEnum.USA, 3));
        await service.CreateAsync(new CreateWeaponRequest(1, "MP40", NationEnum.Germany, 8));

        var americanWeapons = await service.GetByNationAsync(NationEnum.USA);

        Assert.That(americanWeapons, Has.Count.EqualTo(1));
        Assert.That(americanWeapons[0].Name, Is.EqualTo("M1 Garand"));
        Assert.That(americanWeapons[0].Nation, Is.EqualTo(NationEnum.USA));
    }

    [Test]
    public async Task ReplaceNationWeapons_UpdatesCreatesAndDeletes()
    {
        await using var dbContext = CreateDbContext();
        var service = new WeaponService(dbContext);

        var garand = await service.CreateAsync(new CreateWeaponRequest(1, "M1 Garand", NationEnum.USA, 3));
        var thompson = await service.CreateAsync(new CreateWeaponRequest(2, "Thompson", NationEnum.USA, 5));
        var mp40 = await service.CreateAsync(new CreateWeaponRequest(1, "MP40", NationEnum.Germany, 5));

        var replaced = await service.ReplaceNationWeaponsAsync(
            NationEnum.USA,
            [
                new SaveNationWeaponItem(thompson.Id, 1, "Thompson", 6),
                new SaveNationWeaponItem(null, 2, "BAR", 4)
            ]);

        Assert.That(replaced, Is.True);

        var americanWeapons = await service.GetByNationAsync(NationEnum.USA);

        Assert.That(americanWeapons, Has.Count.EqualTo(2));
        Assert.That(americanWeapons[0].Id, Is.EqualTo(thompson.Id));
        Assert.That(americanWeapons[0].DisplayOrder, Is.EqualTo(1));
        Assert.That(americanWeapons[0].Weight, Is.EqualTo(6));
        Assert.That(americanWeapons[1].Id, Is.GreaterThan(0));
        Assert.That(americanWeapons[1].Name, Is.EqualTo("BAR"));
        Assert.That(americanWeapons[1].Weight, Is.EqualTo(4));

        Assert.That(await service.GetByIdAsync(garand.Id), Is.Null);

        var germanWeapons = await service.GetByNationAsync(NationEnum.Germany);
        Assert.That(germanWeapons, Has.Count.EqualTo(1));
        Assert.That(germanWeapons[0].Id, Is.EqualTo(mp40.Id));
    }

    [Test]
    public async Task ReplaceNationWeapons_SwapsDisplayOrders()
    {
        await using var dbContext = CreateDbContext();
        var service = new WeaponService(dbContext);

        var first = await service.CreateAsync(new CreateWeaponRequest(1, "MP40", NationEnum.Germany, 5));
        var second = await service.CreateAsync(new CreateWeaponRequest(2, "Kar98k", NationEnum.Germany, 5));

        var replaced = await service.ReplaceNationWeaponsAsync(
            NationEnum.Germany,
            [
                new SaveNationWeaponItem(first.Id, 2, "MP40", 5),
                new SaveNationWeaponItem(second.Id, 1, "Kar98k", 5)
            ]);

        Assert.That(replaced, Is.True);

        var germanWeapons = await service.GetByNationAsync(NationEnum.Germany);

        Assert.That(germanWeapons[0].Id, Is.EqualTo(second.Id));
        Assert.That(germanWeapons[1].Id, Is.EqualTo(first.Id));
    }

    [Test]
    public async Task ReplaceNationWeapons_ReturnsFalseForWeaponFromAnotherNation()
    {
        await using var dbContext = CreateDbContext();
        var service = new WeaponService(dbContext);

        var germanWeapon = await service.CreateAsync(new CreateWeaponRequest(1, "MP40", NationEnum.Germany, 5));

        var replaced = await service.ReplaceNationWeaponsAsync(
            NationEnum.USA,
            [new SaveNationWeaponItem(germanWeapon.Id, 1, "MP40", 5)]);

        Assert.That(replaced, Is.False);
        Assert.That((await service.GetByNationAsync(NationEnum.Germany)).Single().Name, Is.EqualTo("MP40"));
    }

    private static WeaponDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<WeaponDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new WeaponDbContext(options);
    }
}
