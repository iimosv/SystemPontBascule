using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WB.Domain.Entities;

namespace WB.Persistence;

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WB.Domain.Entities; // Assure-toi que le chemin vers tes entités est correct

public class ApplicationDbContext : IdentityDbContext<AppUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    // Tables principales
    public DbSet<WeighingOperations> WeighingOperations { get; set; }
    public DbSet<DualContainerOperation> DualContainerOperations { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // ⚠️ Obligatoire pour Identity
        base.OnModelCreating(builder);

        // --- Configuration : WeighingOperations (Simple) ---
        builder.Entity<WeighingOperations>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OperationNumber).IsRequired().HasMaxLength(50);
            entity.Property(e => e.TruckPlateNumber).IsRequired().HasMaxLength(20);
            entity.Property(e => e.ContainerNumber).HasMaxLength(15);

            entity.HasIndex(e => e.OperationNumber).IsUnique();
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.TruckPlateNumber);
        });

        // --- Configuration : DualContainerOperation (2x20') ---
        builder.Entity<DualContainerOperation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OperationNumber).IsRequired().HasMaxLength(50);
            entity.Property(e => e.TruckPlateNumber).IsRequired().HasMaxLength(20);

            // Un conteneur standard ISO fait 11 caractères (ex: MSKU1234567)
            entity.Property(e => e.Container1Number).HasMaxLength(11);
            entity.Property(e => e.Container2Number).HasMaxLength(11);

            entity.HasIndex(e => e.OperationNumber).IsUnique();
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.TruckPlateNumber);
        });
    }
}