using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WB.Domain.Entities;

namespace WB.Persistence;

// 👉 On hérite de IdentityDbContext<AppUser> au lieu de DbContext simple.
//    IdentityDbContext ajoute automatiquement les tables :
//    AspNetUsers, AspNetRoles, AspNetUserRoles, etc.
public class ApplicationDbContext : IdentityDbContext<AppUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    // DbSet = une table dans la base de données
    public DbSet<WeighingOperations> WeighingOperations { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // ⚠️ Toujours appeler base.OnModelCreating pour que Identity fonctionne
        base.OnModelCreating(builder);

        // Configuration de la table WeighingOperations
        builder.Entity<WeighingOperations>(entity =>
        {
            entity.HasKey(e => e.Id); // Clé primaire

            // Contraintes sur les champs importants
            entity.Property(e => e.OperationNumber)
                  .IsRequired()
                  .HasMaxLength(50);

            entity.Property(e => e.TruckPlateNumber)
                  .IsRequired()
                  .HasMaxLength(20);

            entity.Property(e => e.ContainerNumber)
                  .HasMaxLength(15);

            // Index pour accélérer les recherches fréquentes
            entity.HasIndex(e => e.OperationNumber).IsUnique(); // Un numéro unique
            entity.HasIndex(e => e.Timestamp);                  // Recherche par date rapide
            entity.HasIndex(e => e.TruckPlateNumber);           // Recherche par plaque rapide
            entity.HasIndex(e => e.ContainerNumber);            // Recherche par conteneur
        });

    }

}