using MandagsSpil.Api.Validation;
using MandagsSpil.Shared.Contracts;

namespace MandagsSpil.Api.Tests;

public class WeaponValidationTests
{
    [Test]
    public void ValidateNationWeapons_AcceptsBalancedTotal()
    {
        var weapons = new List<SaveNationWeaponItem>
        {
            new(null, 1, "MP40", 1),
            new(null, 2, "Kar98k", 3),
            new(null, 3, "Gewehr 43", 11)
        };

        Assert.That(WeaponValidation.ValidateNationWeapons(NationEnum.Germany, weapons), Is.Null);
    }

    [Test]
    public void ValidateNationWeapons_RejectsUnbalancedTotal()
    {
        var weapons = new List<SaveNationWeaponItem>
        {
            new(null, 1, "MP40", 1),
            new(null, 2, "Kar98k", 3),
            new(null, 3, "Gewehr 43", 10)
        };

        var error = WeaponValidation.ValidateNationWeapons(NationEnum.Germany, weapons);

        Assert.That(error, Is.Not.Null);
        Assert.That(error, Does.Contain("15"));
        Assert.That(error, Does.Contain("14"));
    }

    [Test]
    public void ValidateNationWeapons_RejectsDuplicateDisplayOrder()
    {
        var weapons = new List<SaveNationWeaponItem>
        {
            new(null, 1, "MP40", 5),
            new(null, 1, "Kar98k", 5)
        };

        var error = WeaponValidation.ValidateNationWeapons(NationEnum.Germany, weapons);

        Assert.That(error, Is.EqualTo("Display order 1 is used more than once."));
    }

    [Test]
    public void ValidateNationWeapons_AllowsEmptyNation()
    {
        Assert.That(WeaponValidation.ValidateNationWeapons(NationEnum.USA, []), Is.Null);
    }
}
