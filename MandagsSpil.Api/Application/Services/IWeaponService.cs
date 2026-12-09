using MandagsSpil.Shared.Contracts;

namespace MandagsSpil.Api.Services;

public interface IWeaponService
{
    Task<IReadOnlyList<WeaponDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WeaponDto>> GetByNationAsync(NationEnum nation, CancellationToken cancellationToken = default);

    Task<WeaponDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<WeaponDto> CreateAsync(CreateWeaponRequest request, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(int id, UpdateWeaponRequest request, CancellationToken cancellationToken = default);

    Task<bool> UpdateWeightAsync(int id, int weight, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the complete weapon list for a nation. Items with an id are updated,
    /// items without an id are created and existing weapons missing from the list are deleted.
    /// Returns false when an id does not belong to the nation.
    /// </summary>
    Task<bool> ReplaceNationWeaponsAsync(
        NationEnum nation,
        IReadOnlyList<SaveNationWeaponItem> weapons,
        CancellationToken cancellationToken = default);
}
