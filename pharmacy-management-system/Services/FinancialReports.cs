using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;

namespace pharmacy_management_system.Services;

public sealed record FinanceDay(DateTime Date, int Ventes, decimal Chiffre, decimal Avoirs, decimal Paiements,
    decimal Remboursements, decimal Depenses)
{
    public decimal VentesNettes => Chiffre - Avoirs;
    public decimal FluxNet => Paiements - Remboursements - Depenses;
    public decimal[] Values => [Ventes, Chiffre, Avoirs, VentesNettes, Paiements, Remboursements, Depenses, FluxNet];
}

public sealed record FinanceReport(DateTime Debut, DateTime Fin, IReadOnlyList<FinanceDay> Jours,
    FinanceDay Total, decimal Creances, IReadOnlyList<FinanceAmount> PaiementsParMode,
    IReadOnlyList<FinanceAmount> DepensesParCategorie);

public sealed record FinanceAmount(string Libelle, decimal Montant);

public sealed class FinancialReports(ApplicationDbContext db)
{
    public async Task<FinanceReport> ChargerAsync(DateTime debut, DateTime fin)
    {
        debut = debut.Date;
        fin = fin.Date;
        if (debut > fin || fin > DateTime.Today || (fin - debut).Days >= 366)
            throw new InvalidOperationException("Choisissez une période de 366 jours maximum, jusqu’à aujourd’hui.");

        var stop = fin.AddDays(1);
        var sales = db.Ventes.AsNoTracking().Where(item => item.Statut == "Valide");
        var salesByDay = await sales.Where(item => item.DateVente >= debut && item.DateVente < stop)
            .GroupBy(item => item.DateVente.Date).Select(group => new { Jour = group.Key, Nombre = group.Count(), Total = group.Sum(item => item.MontantTotal) })
            .ToDictionaryAsync(item => item.Jour);
        var payments = db.Paiements.AsNoTracking().Where(item => item.Vente.Statut == "Valide" && item.DatePaiement >= debut && item.DatePaiement < stop);
        var payByDay = await payments.GroupBy(item => item.DatePaiement.Date).Select(group => new { Jour = group.Key, Total = group.Sum(item => item.Montant) })
            .ToDictionaryAsync(item => item.Jour, item => item.Total);
        var credits = await db.RetoursVente.AsNoTracking().Where(item => item.Date >= debut && item.Date < stop)
            .GroupBy(item => item.Date.Date).Select(group => new { Jour = group.Key, Avoirs = group.Sum(item => item.Avoir), Remboursements = group.Sum(item => item.Remboursement) })
            .ToDictionaryAsync(item => item.Jour);
        var expenses = db.Depenses.AsNoTracking().Where(item => item.Annulation == null && item.Date >= debut && item.Date < stop);
        var expenseByDay = await expenses.GroupBy(item => item.Date.Date).Select(group => new { Jour = group.Key, Total = group.Sum(item => item.Montant) })
            .ToDictionaryAsync(item => item.Jour, item => item.Total);
        var jours = Enumerable.Range(0, (fin - debut).Days + 1).Select(index =>
        {
            var day = debut.AddDays(index);
            var sales = salesByDay.GetValueOrDefault(day);
            var returns = credits.GetValueOrDefault(day);
            return new FinanceDay(day, sales?.Nombre ?? 0, sales?.Total ?? 0, returns?.Avoirs ?? 0,
                payByDay.GetValueOrDefault(day), returns?.Remboursements ?? 0, expenseByDay.GetValueOrDefault(day));
        }).ToList();
        var sum = new FinanceDay(fin, jours.Sum(day => day.Ventes), jours.Sum(day => day.Chiffre), jours.Sum(day => day.Avoirs),
            jours.Sum(day => day.Paiements), jours.Sum(day => day.Remboursements), jours.Sum(day => day.Depenses));
        var receivables = await db.Positions(sales).Where(row => row.Net > row.Encaisse).SumAsync(row => row.Net - row.Encaisse);
        var methods = await payments.GroupBy(item => item.ModePaiement)
            .Select(group => new FinanceAmount(group.Key == "Especes" ? "Espèces" : group.Key, group.Sum(item => item.Montant))).ToListAsync();
        var categories = await expenses.GroupBy(item => item.Categorie)
            .Select(group => new FinanceAmount(group.Key, group.Sum(item => item.Montant))).ToListAsync();
        return new FinanceReport(debut, fin, jours, sum, receivables, methods, categories);
    }
}

public static class FinanceExports
{
    public static readonly string[] Headings = ["Date", "Ventes", "CA brut", "Avoirs", "Ventes nettes", "Encaissements", "Remboursements", "Dépenses", "Flux net"];
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public static byte[] Csv(FinanceReport report)
    {
        var content = new StringBuilder().AppendLine(string.Join(';', Headings.Select(CsvCell)));
        foreach (var day in report.Jours)
            content.AppendLine(string.Join(';', Entries(day.Date.ToString("dd/MM/yyyy"), day).Select(CsvCell)));
        content.AppendLine(string.Join(';', Entries("Total", report.Total).Select(CsvCell)));
        content.AppendLine(CsvCell("Créances actuelles") + ";" + report.Creances.ToString("0.00", French));
        foreach (var row in report.PaiementsParMode)
            content.AppendLine(CsvCell("Encaissements · " + row.Libelle) + ";" + row.Montant.ToString("0.00", French));
        foreach (var row in report.DepensesParCategorie)
            content.AppendLine(CsvCell("Dépenses · " + row.Libelle) + ";" + row.Montant.ToString("0.00", French));
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(content.ToString())];
    }

    public static string CsvCell(string text)
    {
        if (text.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@' && !decimal.TryParse(text, French, out _))
            text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }

    public static byte[] Excel(FinanceReport report)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Flux quotidiens");
        for (var column = 0; column < Headings.Length; column++)
            sheet.Cell(1, column + 1).Value = Headings[column];
        var row = 2;
        foreach (var day in report.Jours)
        {
            sheet.Cell(row, 1).Value = day.Date;
            sheet.Cell(row, 1).Style.NumberFormat.Format = "dd/mm/yyyy";
            WriteAmounts(sheet, row++, day);
        }
        sheet.Cell(row, 1).Value = "TOTAL";
        WriteAmounts(sheet, row, report.Total);
        sheet.Row(row).Style.Font.Bold = true;
        sheet.Columns(3, 9).Style.NumberFormat.Format = "#,##0.00";
        sheet.Columns().Width = 17;
        sheet.Row(1).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        var summary = workbook.Worksheets.Add("Ventilation");
        summary.Cell(1, 1).Value = "Créances actuelles";
        summary.Cell(1, 2).Value = report.Creances;
        row = 3;
        foreach (var amount in report.PaiementsParMode.Select(item => new FinanceAmount("Encaissements · " + item.Libelle, item.Montant))
            .Concat(report.DepensesParCategorie.Select(item => new FinanceAmount("Dépenses · " + item.Libelle, item.Montant))))
        {
            summary.Cell(row, 1).Value = amount.Libelle;
            summary.Cell(row++, 2).Value = amount.Montant;
        }
        summary.Column(1).Width = 42;
        summary.Column(2).Width = 20;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteAmounts(IXLWorksheet sheet, int row, FinanceDay day)
    {
        var column = 2;
        foreach (var amount in day.Values)
            sheet.Cell(row, column++).Value = amount;
    }

    public static byte[] Pdf(FinanceReport report) => NovaPdf.Table("Rapport financier",
        [$"Du {report.Debut:dd/MM/yyyy} au {report.Fin:dd/MM/yyyy}   ·   Montants en MAD",
            "Flux net = encaissements − remboursements − dépenses",
            $"Créances actuelles : {NovaPdf.Money(report.Creances)}"],
        ["Date", "Ventes", "CA brut", "Avoirs", "Ventes nettes", "Encaissé", "Remboursé", "Dépenses", "Flux net"],
        report.Jours.Select(day => Entries(day.Date.ToString("dd/MM/yyyy"), day)).Append(Entries("Total", report.Total)),
        [62, 41, 56, 54, 68, 56, 62, 58, 58]);

    private static string[] Entries(string label, FinanceDay day) =>
        [label, day.Ventes.ToString(French), .. day.Values.Skip(1).Select(value => value.ToString("0.00", French))];
}
