using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Models;
using System.Security.Claims;
using pharmacy_management_system.Services;

namespace pharmacy_management_system.Data
{
    public class ApplicationDbContext : DbContext
    {
        private readonly IHttpContextAccessor? _http;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options, IHttpContextAccessor? http = null)
            : base(options)
        {
            _http = http;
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
        public DbSet<MouvementStock> MouvementsStock => Set<MouvementStock>();
        public DbSet<SessionInventaire> SessionsInventaire => Set<SessionInventaire>();
        public DbSet<ComptageStock> ComptagesStock => Set<ComptageStock>();
        public DbSet<RetourVente> RetoursVente => Set<RetourVente>();
        public DbSet<Depense> Depenses => Set<Depense>();
        public DbSet<Facture> Factures => Set<Facture>();
        public DbSet<ParametresPharmacie> Parametres => Set<ParametresPharmacie>();
        public DbSet<NotificationLue> NotificationsLues => Set<NotificationLue>();
        public DbSet<EntreeAudit> JournalAudit => Set<EntreeAudit>();
        public DbSet<Sauvegarde> Sauvegardes => Set<Sauvegarde>();

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            AjouterAudit();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            AjouterAudit();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void AjouterAudit()
        {
            var entries = ChangeTracker.Entries().ToArray();
            if (entries.Any(entry => entry.Entity is EntreeAudit && entry.State is EntityState.Modified or EntityState.Deleted))
                throw new InvalidOperationException("Le journal d’activité est en ajout seul.");

            var request = _http?.HttpContext;
            var user = request?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return;

            foreach (var entry in entries.Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && entry.Entity is not (EntreeAudit or NotificationLue or MouvementStock or LigneVente or LigneApprovisionnement)))
            {
                var key = entry.Metadata.FindPrimaryKey()?.Properties[0];
                var property = key is null ? null : entry.Property(key.Name);
                JournalAudit.Add(new EntreeAudit
                {
                    DateUtc = DateTime.UtcNow,
                    EmployeId = int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null,
                    Employe = OperationsLog.Limiter(user.Identity.Name ?? "", 200),
                    Action = entry.State switch { EntityState.Added => "Création", EntityState.Deleted => "Suppression", _ => "Modification" },
                    Cible = entry.Metadata.ClrType.Name,
                    Reference = property?.IsTemporary != false ? "" : property.CurrentValue?.ToString() ?? "",
                    Requete = OperationsLog.Limiter(request!.TraceIdentifier, 100)
                });
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<EntreeAudit>().ToTable("JournalAudit", table => table.HasTrigger("TR_JournalAudit_AjoutSeul"));
            modelBuilder.Entity<EntreeAudit>().HasIndex(entry => entry.DateUtc);
            modelBuilder.Entity<ParametresPharmacie>().Property(item => item.Id).ValueGeneratedNever();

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
