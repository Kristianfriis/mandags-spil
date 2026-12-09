using MandagsSpil.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MandagsSpil.Api.Infrastructure.Persistence;

public sealed class WeaponDbContext(DbContextOptions<WeaponDbContext> options) : DbContext(options)
{
    public DbSet<Weapon> Weapons => Set<Weapon>();

    public DbSet<WeaponWeight> WeaponWeights => Set<WeaponWeight>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Weapon>(entity =>
        {
            entity.ToTable("Weapons");
            entity.HasKey(weapon => weapon.Id);
            entity.Property(weapon => weapon.Name).HasMaxLength(100).IsRequired();
            entity.Property(weapon => weapon.Nation).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.HasIndex(weapon => new { weapon.Nation, weapon.DisplayOrder }).IsUnique();
        });

        modelBuilder.Entity<WeaponWeight>(entity =>
        {
            entity.ToTable("WeaponWeights");
            entity.HasKey(weight => weight.Id);

            entity.HasOne(weight => weight.Weapon)
                .WithOne(weapon => weapon.Weight)
                .HasForeignKey<WeaponWeight>(weight => weight.WeaponId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(weight => weight.WeaponId).IsUnique();
        });
    }
}
