using MandagsSpil.Shared.Contracts;

namespace MandagsSpil.Api.Domain.Entities;

public sealed class Weapon
{
    public int Id { get; set; }

    public int DisplayOrder { get; set; }

    public string Name { get; set; } = string.Empty;

    public NationEnum Nation { get; set; }

    public WeaponWeight Weight { get; set; } = null!;
}
