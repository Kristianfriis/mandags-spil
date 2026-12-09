namespace MandagsSpil.Api.Domain.Entities;

public sealed class WeaponWeight
{
    public int Id { get; set; }

    public int WeaponId { get; set; }

    public int Weight { get; set; }

    public Weapon Weapon { get; set; } = null!;
}
