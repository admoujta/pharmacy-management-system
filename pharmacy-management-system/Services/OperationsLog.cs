using pharmacy_management_system.Data;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services;

public sealed record EmployeOperation(int Id, string Nom)
{
    public string NomJournal => OperationsLog.Limiter(Nom, 200);
}

public static class OperationsLog
{
    public const string Vente = "Vente";
    public const string Approvisionnement = "Approvisionnement";
    public const string Inventaire = "Inventaire";
    public const string Quarantaine = "Quarantaine";

    public static void Stock(this ApplicationDbContext db, Lot lot, string type, int reference, int delta,
        EmployeOperation employe) => db.MouvementsStock.Add(new MouvementStock
    {
        IdLot = lot.IdLot, Produit = Limiter(lot.Medicament.Nom, 160), Lot = Limiter(lot.NumeroLot, 100),
        Type = type, Reference = reference, Quantite = delta, Date = DateTime.Now,
        StockApres = lot.QuantiteStock, EmployeId = employe.Id, Employe = employe.NomJournal
    });

    public static string Limiter(string value, int max) => value.Length <= max ? value : value[..max];
}
