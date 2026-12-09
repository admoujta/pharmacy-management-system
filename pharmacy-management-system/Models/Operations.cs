using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace pharmacy_management_system.Models;

[Index(nameof(IdLot), nameof(Id))]
public sealed class MouvementStock
{
    public long Id { get; set; }
    public int IdLot { get; set; }
    [MaxLength(160)] public string Produit { get; set; } = "";
    [MaxLength(100)] public string Lot { get; set; } = "";
    [MaxLength(32)] public string Type { get; set; } = "";
    public int Reference { get; set; }
    public int Quantite { get; set; }
    public int? StockApres { get; set; }
    public DateTime Date { get; set; }
    public int? EmployeId { get; set; }
    [MaxLength(200)] public string Employe { get; set; } = "";
    public bool Historique { get; set; }
}

public sealed class SessionInventaire
{
    public int Id { get; set; }
    [MaxLength(120)] public string Libelle { get; set; } = "";
    [MaxLength(20)] public string Statut { get; set; } = "Ouvert";
    public DateTime Ouverture { get; set; }
    public DateTime? Cloture { get; set; }
    public int AuteurId { get; set; }
    [MaxLength(200)] public string Auteur { get; set; } = "";
    public int? ValidateurId { get; set; }
    [MaxLength(200)] public string? Validateur { get; set; }
    public List<ComptageStock> Comptages { get; set; } = [];
}

[PrimaryKey(nameof(SessionInventaireId), nameof(IdLot))]
public sealed class ComptageStock
{
    public int SessionInventaireId { get; set; }
    public int IdLot { get; set; }
    [MaxLength(160)] public string Produit { get; set; } = "";
    [MaxLength(100)] public string Lot { get; set; } = "";
    public long DernierMouvement { get; set; }
    public int Attendu { get; set; }
    public int? Compte { get; set; }
    public int? CompteurId { get; set; }
    [MaxLength(200)] public string? Compteur { get; set; }
}

[Index(nameof(IdVente))]
[Index(nameof(IdLigneVente))]
public sealed class RetourVente
{
    public int Id { get; set; }
    public int IdVente { get; set; }
    public int IdLigneVente { get; set; }
    public int IdLot { get; set; }
    [MaxLength(160)] public string Produit { get; set; } = "";
    [MaxLength(100)] public string Lot { get; set; } = "";
    public int Quantite { get; set; }
    [Precision(18, 2)] public decimal Avoir { get; set; }
    [Precision(18, 2)] public decimal Remboursement { get; set; }
    [MaxLength(20)] public string? Mode { get; set; }
    [MaxLength(250)] public string Motif { get; set; } = "";
    public DateTime Date { get; set; }
    public int EmployeId { get; set; }
    [MaxLength(200)] public string Employe { get; set; } = "";
}

[Index(nameof(Date))]
public sealed class Depense
{
    public int Id { get; set; }
    [MaxLength(150)] public string Libelle { get; set; } = "";
    [MaxLength(50)] public string Categorie { get; set; } = "";
    [Precision(18, 2)] public decimal Montant { get; set; }
    public DateTime Date { get; set; }
    public int EmployeId { get; set; }
    [MaxLength(200)] public string Employe { get; set; } = "";
    public DateTime? Annulation { get; set; }
    [MaxLength(200)] public string? MotifAnnulation { get; set; }
}

[Index(nameof(IdVente), IsUnique = true)]
public sealed class Facture
{
    public int Id { get; set; }
    public int IdVente { get; set; }
    [MaxLength(200)] public string Client { get; set; } = "";
    public DateTime Emission { get; set; }
    [Precision(18, 2)] public decimal Montant { get; set; }
    public int EmployeId { get; set; }
    public string Instantane { get; set; } = "";
}

public sealed class ParametresPharmacie
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Nom { get; set; } = "Pharmacie Nova";
    [StringLength(250)] public string? Adresse { get; set; }
    [StringLength(40)] public string? Telephone { get; set; }
    [EmailAddress, StringLength(160)] public string? Courriel { get; set; }
    [StringLength(80)] public string? IdentifiantFiscal { get; set; }
    [StringLength(160)] public string? PiedFacture { get; set; }
}

[PrimaryKey(nameof(EmployeId), nameof(Cle))]
public sealed class NotificationLue
{
    public int EmployeId { get; set; }
    [MaxLength(120)] public string Cle { get; set; } = "";
    public DateTime Date { get; set; }
}

public sealed class EntreeAudit
{
    public long Id { get; set; }
    public DateTime DateUtc { get; set; }
    public int? EmployeId { get; set; }
    [MaxLength(200)] public string Employe { get; set; } = "";
    [MaxLength(48)] public string Action { get; set; } = "";
    [MaxLength(48)] public string Cible { get; set; } = "";
    [MaxLength(100)] public string Reference { get; set; } = "";
    [MaxLength(100)] public string Requete { get; set; } = "";
}

public sealed class Sauvegarde
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    [MaxLength(80)] public string Fichier { get; set; } = "";
    [MaxLength(24)] public string Statut { get; set; } = "";
    public int EmployeId { get; set; }
    [MaxLength(200)] public string Employe { get; set; } = "";
}
