using MandagsSpil.Api.Services;
using MandagsSpil.Api.Validation;
using MandagsSpil.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MandagsSpil.Api.Endpoints;

public static class WeaponsEndpoints
{
    public static RouteGroupBuilder MapWeaponsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/weapons")
            .WithTags("Weapons");

        group.MapGet("/", async Task<IResult> (
            IWeaponService service,
            CancellationToken cancellationToken) =>
        {
            return Results.Ok(await service.GetAllAsync(cancellationToken));
        })
        .WithName("GetWeapons");

        group.MapGet("/{id:int}", async Task<IResult> (
            int id,
            IWeaponService service,
            CancellationToken cancellationToken) =>
        {
            var weapon = await service.GetByIdAsync(id, cancellationToken);

            return weapon is null ? Results.NotFound() : Results.Ok(weapon);
        })
        .WithName("GetWeaponById");

        group.MapGet("/by-nation/{nation}", async Task<IResult> (
            NationEnum nation,
            IWeaponService service,
            CancellationToken cancellationToken) =>
        {
            if (!WeaponValidation.IsSupportedNation(nation))
            {
                return Results.BadRequest(WeaponValidation.InvalidNationMessage);
            }

            return Results.Ok(await service.GetByNationAsync(nation, cancellationToken));
        })
        .WithName("GetWeaponsByNation");

        group.MapPost("/", async Task<IResult> (
            CreateWeaponRequest request,
            IWeaponService service,
            CancellationToken cancellationToken) =>
        {
            var validationError = WeaponValidation.ValidateWeapon(request.DisplayOrder, request.Name, request.Nation, request.Weight);
            if (validationError is not null)
            {
                return Results.BadRequest(validationError);
            }

            try
            {
                var weapon = await service.CreateAsync(request, cancellationToken);
                return Results.Created($"/api/weapons/{weapon.Id}", weapon);
            }
            catch (DbUpdateException)
            {
                return Results.Conflict(WeaponValidation.DuplicateWeaponMessage);
            }
        })
        .WithName("CreateWeapon");

        group.MapPut("/{id:int}", async Task<IResult> (
            int id,
            UpdateWeaponRequest request,
            IWeaponService service,
            CancellationToken cancellationToken) =>
        {
            var validationError = WeaponValidation.ValidateWeapon(request.DisplayOrder, request.Name, request.Nation, request.Weight);
            if (validationError is not null)
            {
                return Results.BadRequest(validationError);
            }

            try
            {
                var updated = await service.UpdateAsync(id, request, cancellationToken);
                return updated ? Results.NoContent() : Results.NotFound();
            }
            catch (DbUpdateException)
            {
                return Results.Conflict(WeaponValidation.DuplicateWeaponMessage);
            }
        })
        .WithName("UpdateWeapon");

        group.MapPatch("/UpdateWeight/{id:int}", async Task<IResult> (
            int id,
            UpdateWeaponWeightRequest request,
            IWeaponService service,
            CancellationToken cancellationToken) =>
        {
            if (request.Weight <= 0)
            {
                return Results.BadRequest("Weight must be greater than zero.");
            }

            var updated = await service.UpdateWeightAsync(id, request.Weight, cancellationToken);
            return updated ? Results.NoContent() : Results.NotFound();
        })
        .WithName("UpdateWeight");
        
        group.MapDelete("/{id:int}", async Task<IResult> (
            int id,
            IWeaponService service,
            CancellationToken cancellationToken) =>
        {
            var deleted = await service.DeleteAsync(id, cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteWeapon");

        group.MapPut("/nation/{nation}", async Task<IResult> (
            NationEnum nation,
            IReadOnlyList<SaveNationWeaponItem> request,
            IWeaponService service,
            CancellationToken cancellationToken) =>
        {
            if (!WeaponValidation.IsSupportedNation(nation))
            {
                return Results.BadRequest(WeaponValidation.InvalidNationMessage);
            }

            var validationError = WeaponValidation.ValidateNationWeapons(nation, request);
            if (validationError is not null)
            {
                return Results.BadRequest(validationError);
            }

            var replaced = await service.ReplaceNationWeaponsAsync(nation, request, cancellationToken);

            if (!replaced)
            {
                return Results.BadRequest("One or more weapons do not belong to the given nation.");
            }

            return Results.Ok(await service.GetByNationAsync(nation, cancellationToken));
        })
        .WithName("ReplaceNationWeapons");

        return group;
    }
}
