namespace MandagsSpil.Shared.Contracts;

public static class WeaponWeightRules
{
    /// <summary>
    /// Every weapon type contributes this much weight to its nation's total budget.
    /// </summary>
    public const int WeightBudgetPerWeapon = 5;

    public static int GetTotalWeightBudget(int weaponCount) => weaponCount * WeightBudgetPerWeapon;
}
