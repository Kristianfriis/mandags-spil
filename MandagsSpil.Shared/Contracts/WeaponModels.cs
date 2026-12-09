namespace MandagsSpil.Shared.Contracts;

public sealed record WeaponDto(int Id, int DisplayOrder, string Name, NationEnum Nation, int Weight);

public sealed record CreateWeaponRequest(int DisplayOrder, string Name, NationEnum Nation, int Weight);

public sealed record UpdateWeaponRequest(int DisplayOrder, string Name, NationEnum Nation, int Weight);

public sealed record UpdateWeaponWeightRequest(int Weight);

/// <summary>
/// One weapon in a full replacement of a nation's weapon list.
/// A null <paramref name="Id"/> creates a new weapon; omitted existing weapons are deleted.
/// </summary>
public sealed record SaveNationWeaponItem(int? Id, int DisplayOrder, string Name, int Weight);
