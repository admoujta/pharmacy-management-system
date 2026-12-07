using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Categorie> Categories { get; set; }
        public DbSet<Medicament> Medicaments { get; set; }
        public DbSet<Lot> Lots { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Utilisateur> Utilisateurs { get; set; }
        public DbSet<Fournisseur> Fournisseurs { get; set; }
        public DbSet<Approvisionnement> Approvisionnements { get; set; }
        public DbSet<LigneApprovisionnement> LignesApprovisionnement { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<Vente> Ventes { get; set; }
        public DbSet<LigneVente> LignesVente { get; set; }
        public DbSet<Paiement> Paiements { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Medicament>()
                .HasOne(m => m.Categorie)
                .WithMany()
                .HasForeignKey(m => m.IdCategorie)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Lot>()
                .HasOne(l => l.Medicament)
                .WithMany()
                .HasForeignKey(l => l.IdMedicament)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Utilisateur>()
                .HasOne(u => u.Role)
                .WithMany()
                .HasForeignKey(u => u.IdRole)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Approvisionnement>()
                .HasOne(a => a.Fournisseur)
                .WithMany()
                .HasForeignKey(a => a.IdFournisseur)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Approvisionnement>()
                .HasOne(a => a.Utilisateur)
                .WithMany()
                .HasForeignKey(a => a.IdUtilisateur)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LigneApprovisionnement>()
                .HasOne(l => l.Approvisionnement)
                .WithMany(a => a.Lignes)
                .HasForeignKey(l => l.IdApprovisionnement)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LigneApprovisionnement>()
                .HasOne(l => l.Lot)
                .WithMany()
                .HasForeignKey(l => l.IdLot)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Vente>()
                .HasOne(v => v.Utilisateur)
                .WithMany()
                .HasForeignKey(v => v.IdUtilisateur)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Vente>()
                .HasOne(v => v.Client)
                .WithMany()
                .HasForeignKey(v => v.IdClient)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LigneVente>()
                .HasOne(l => l.Vente)
                .WithMany(v => v.Lignes)
                .HasForeignKey(l => l.IdVente)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LigneVente>()
                .HasOne(l => l.Lot)
                .WithMany()
                .HasForeignKey(l => l.IdLot)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Paiement>()
                .HasOne(p => p.Vente)
                .WithMany()
                .HasForeignKey(p => p.IdVente)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}