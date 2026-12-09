using pharmacy_management_system.Services;

namespace pharmacy_management_system.ViewModels;

public sealed class DashboardViewModel
{
    public required DashboardPeriod Period { get; init; }
    public decimal VentesJour { get; init; }
    public int NombreVentesJour { get; init; }
    public decimal VentesSemaine { get; init; }
    public decimal VentesMois { get; init; }
    public decimal PaiementsCollectes { get; init; }
    public decimal ResteARecevoir { get; init; }
    public int NombreMedicaments { get; init; }
    public long StockDisponible { get; init; }
    public int NombreClients { get; init; }
    public int Ruptures { get; init; }
    public int StockFaible { get; init; }
    public int LotsPerimes { get; init; }
    public int Expirations30 { get; init; }
    public int Expirations60 { get; init; }
    public int Expirations90 { get; init; }
    public bool GestionStock { get; init; }
    public IReadOnlyList<DashboardDay> VentesParJour { get; init; } = [];
    public IReadOnlyList<DashboardPoint> MeilleuresVentes { get; init; } = [];
    public IReadOnlyList<DashboardPoint> RevenusParCategorie { get; init; } = [];
    public IReadOnlyList<DashboardPoint> ModesPaiement { get; init; } = [];
    public IReadOnlyList<DashboardTransaction> VentesRecentes { get; init; } = [];
    public IReadOnlyList<DashboardTransaction> ApprovisionnementsRecents { get; init; } = [];
    public IReadOnlyList<InventoryAlert> Alerts { get; init; } = [];
}

public sealed record DashboardPeriod(string Key, DateTime Start, DateTime End, string? Error)
{
    public static DashboardPeriod Resolve(string? key, DateTime? start, DateTime? end, DateTime today)
    {
        const string custom = "personnalise";
        const string fallback = "14";
        if (key == custom && start is { } from && end is { } to &&
            from.Date <= to.Date && to.Date <= today && (to.Date - from.Date).Days < 366)
            return new(custom, from.Date, to.Date, null);

        var days = key switch { "1" => 1, "7" => 7, "30" => 30, _ => 14 };
        return new(days == 14 ? fallback : days.ToString(), today.AddDays(1 - days), today,
            key == custom ? "Choisissez une période valide de 366 jours maximum, jusqu’à aujourd’hui." : null);
    }
}

public sealed record DashboardDay(string Libelle, decimal Montant, int Ventes);
public sealed record DashboardPoint(string Libelle, decimal Valeur);
public sealed record DashboardTransaction(int Id, DateTime Date, string Tiers, decimal Montant, string Statut);
public sealed record GlobalSearchResult(string Controller, int Id, string Title, string? Detail);
