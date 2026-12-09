using MandagsSpil.Shared.Contracts;

namespace MandagsSpil.Api.Validation;

public static class WeaponValidation
{
    public const int MaxNameLength = 100;

    public const string InvalidNationMessage = "Nation must be one of: USA, UK, Germany, USSR.";

    public const string DuplicateWeaponMessage =
        "A weapon with the same nation and display order already exists.";

    public static bool IsSupportedNation(NationEnum nation) =>
        nation is NationEnum.USA or NationEnum.UK or NationEnum.Germany or NationEnum.USSR;

    public static string? ValidateWeapon(int displayOrder, string name, NationEnum nation, int weight)
    {
        if (!IsSupportedNation(nation))
        {
            return InvalidNationMessage;
        }

        if (displayOrder <= 0)
        {
            return "Display order must be greater than zero.";
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return "Name is required.";
        }

        if (name.Trim().Length > MaxNameLength)
        {
            return $"Name must be {MaxNameLength} characters or fewer.";
        }

        if (weight <= 0)
        {
            return "Weight must be greater than zero.";
        }

        return null;
    }

    public static string? ValidateNationWeapons(
        NationEnum nation,
        IReadOnlyList<SaveNationWeaponItem> weapons)
    {
        if (weapons is null)
        {
            return "A list of weapons is required.";
        }

        foreach (var weapon in weapons)
        {
            var validationError = ValidateWeapon(weapon.DisplayOrder, weapon.Name, nation, weapon.Weight);
            if (validationError is not null)
            {
                return validationError;
            }
        }

        var duplicateOrder = weapons
            .GroupBy(weapon => weapon.DisplayOrder)
            .FirstOrDefault(group => group.Count() > 1);

        if (duplicateOrder is not null)
        {
            return $"Display order {duplicateOrder.Key} is used more than once.";
        }

        var totalWeight = weapons.Sum(weapon => weapon.Weight);
        var expectedTotal = WeaponWeightRules.GetTotalWeightBudget(weapons.Count);

        return totalWeight == expectedTotal
            ? null
            : $"Weights must total {expectedTotal} for {weapons.Count} weapon(s), but they total {totalWeight}.";
    }
}
