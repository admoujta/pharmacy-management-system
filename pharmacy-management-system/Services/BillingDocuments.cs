using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services;

public sealed record DocumentLine(string Name, string Lot, int Quantity, decimal Price);
public sealed record SaleDocument(ParametresPharmacie Pharmacy, string Customer, string? CustomerEmail,
    DateTime SaleDate, int SaleId, decimal Total, DocumentLine[] Lines)
{
    public SaleBalance? PaymentAtIssue { get; init; }
}

public sealed class BillingDocuments(ApplicationDbContext db)
{
    public const int SettingsId = 1;

    public Task<ParametresPharmacie> SettingsAsync() => GetSettingsAsync(db);

    public static async Task<ParametresPharmacie> GetSettingsAsync(ApplicationDbContext db) =>
        await db.Parametres.AsNoTracking().SingleOrDefaultAsync(item => item.Id == SettingsId) ?? new();

    public async Task<SaleDocument?> DocumentAsync(int id)
    {
        var sale = await db.Ventes.AsNoTracking().Include(item => item.Client).Include(item => item.Lignes)
            .ThenInclude(line => line.Lot).ThenInclude(lot => lot.Medicament)
            .SingleOrDefaultAsync(item => item.IdVente == id && item.Statut == "Valide");
        if (sale is null)
            return null;
        return Snapshot(sale, await SettingsAsync());
    }

    internal static SaleDocument Snapshot(Vente sale, ParametresPharmacie settings) =>
        new(settings,
            sale.Client is { } client ? $"{client.Prenom} {client.Nom}" : "Client de passage", sale.Client?.Email,
            sale.DateVente, sale.IdVente, sale.MontantTotal,
            sale.Lignes.OrderBy(line => line.IdLigneVente).Select(line => new DocumentLine(
                line.Lot.Medicament.Nom, line.Lot.NumeroLot, line.Quantite, line.PrixUnitaire)).ToArray());

    public async Task<int?> EmettreAsync(int vente, EmployeOperation employee)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var existante = await db.Factures.SingleOrDefaultAsync(item => item.IdVente == vente);
        if (existante is not null)
            return existante.Id;
        var snapshot = await DocumentAsync(vente);
        if (snapshot is null)
            return null;
        var invoice = Issue(snapshot, await db.BalanceAsync(vente, snapshot.Total), employee, DateTime.Now);
        db.Factures.Add(invoice);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return invoice.Id;
    }

    internal static Facture Issue(SaleDocument snapshot, SaleBalance balance, EmployeOperation employee, DateTime date) => new()
    {
        IdVente = snapshot.SaleId, Client = OperationsLog.Limiter(snapshot.Customer, 200), Montant = snapshot.Total,
        Emission = date, EmployeId = employee.Id, Instantane = JsonSerializer.Serialize(snapshot with { PaymentAtIssue = balance })
    };
}

public static class NovaPdf
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-MA");
    private static readonly XBrush Emerald = new XSolidBrush(XColor.FromArgb(6, 78, 59));
    private static readonly XBrush PaleGreen = new XSolidBrush(XColor.FromArgb(230, 246, 238));
    private static readonly XBrush Slate = new XSolidBrush(XColor.FromArgb(71, 85, 105));
    private static readonly XBrush Ink = new XSolidBrush(XColor.FromArgb(15, 23, 42));
    public static string Money(decimal value) => value.ToString("N2", French) + " MAD";

    public static byte[] Facture(Facture facture)
    {
        var sale = JsonSerializer.Deserialize<SaleDocument>(facture.Instantane)!;
        var headings = new[] { "Désignation", "Lot", "Qté", "Prix unitaire", "Montant" };
        var rows = sale.Lines.Select(line => new[]
        {
            line.Name, line.Lot, line.Quantity.ToString(French), Money(line.Price), Money(line.Quantity * line.Price)
        });
        var customer = string.IsNullOrWhiteSpace(sale.CustomerEmail)
            ? sale.Customer : $"{sale.Customer} · {sale.CustomerEmail}";
        string[] details =
        [
            sale.Pharmacy.Adresse ?? "",
            string.Join("   ·   ", new[] { sale.Pharmacy.Telephone, sale.Pharmacy.Courriel,
                string.IsNullOrWhiteSpace(sale.Pharmacy.IdentifiantFiscal) ? null : $"Identifiant fiscal {sale.Pharmacy.IdentifiantFiscal}" }
                .Where(text => !string.IsNullOrWhiteSpace(text))),
            $"Émise le {facture.Emission:dd/MM/yyyy}   ·   Vente n° {sale.SaleId} du {sale.SaleDate:dd/MM/yyyy}",
            $"Client : {customer}"
        ];
        var summary = new List<string> { "Total facturé   " + Money(facture.Montant) };
        if (sale.PaymentAtIssue is { } payment)
        {
            if (payment.Avoirs != 0)
                summary.Add("Avoirs à l’émission   " + Money(payment.Avoirs));
            summary.Add("Encaissé net à l’émission   " + Money(payment.Encaisse));
            summary.Add("Solde à l’émission   " + Money(payment.Reste));
        }
        return Table($"Facture n° {facture.Id:D7}", details, headings, rows, [193, 94, 40, 94, 94],
            [.. summary], sale.Pharmacy.Nom, 2, sale.Pharmacy.PiedFacture);
    }

    public static byte[] Ticket(SaleDocument sale, SaleBalance balance)
    {
        using var document = new PdfDocument();
        document.Info.Title = $"Ticket {sale.SaleId}";
        var parts = sale.Lines.Chunk(32).ToList();
        if (parts.Count == 0)
            parts.Add([]);
        for (var index = 0; index < parts.Count; index++)
        {
            var part = parts[index];
            var page = document.AddPage();
            page.Width = XUnit.FromMillimeter(80);
            var hasAddress = !string.IsNullOrWhiteSpace(sale.Pharmacy.Adresse);
            var last = index == parts.Count - 1;
            var y = hasAddress ? 81d : 68d;
            page.Height = XUnit.FromPoint(y + 28 * part.Length + (last ? 69 : 30));
            using var graphics = XGraphics.FromPdfPage(page);
            var width = page.Width.Point - 20;
            Mark(graphics, 10, 10, 27, monochrome: true);
            Text(graphics, sale.Pharmacy.Nom, 45, 16, width - 35, 12, true);
            Text(graphics, $"Ticket n° {sale.SaleId}   ·   {sale.SaleDate:dd/MM/yyyy}", 10, 43, width, 9, true);
            if (hasAddress)
                Text(graphics, sale.Pharmacy.Adresse!, 10, 57, width, 8);
            graphics.DrawLine(XPens.Black, 10, y - 6, 10 + width, y - 6);
            foreach (var line in part)
            {
                Text(graphics, line.Name, 10, y, width, 9, true);
                Text(graphics, $"{line.Quantity} × {Money(line.Price)}", 10, y + 12, width / 2, 8);
                Text(graphics, Money(line.Price * line.Quantity), 10 + width / 2, y + 12, width / 2, 8, true, right: true);
                y += 28;
            }
            if (last)
            {
                graphics.DrawLine(XPens.Black, 10, y, 10 + width, y);
                var netText = balance.Avoirs == 0 ? "Total" : "Total après avoirs";
                Text(graphics, netText, 10, y + 6, width * .56, 10, true);
                Text(graphics, Money(balance.Net), 10 + width * .56, y + 5, width * .44, 11, true, right: true);
                Text(graphics, $"Encaissé net   {Money(balance.Encaisse)}", 10, y + 25, width, 8);
                Text(graphics, $"Solde   {Money(balance.Reste)}", 10, y + 39, width, 8);
            }
            if (parts.Count > 1)
                Text(graphics, $"{index + 1} / {parts.Count}", 10, page.Height.Point - 18, width, 8, right: true);
        }
        return Save(document);
    }

    public static byte[] Table(string title, IEnumerable<string> details, string[] headings,
        IEnumerable<string[]> rows, int[] widths, string[]? summary = null, string pharmacy = "Pharmacie Nova",
        int numericFrom = 1, string? note = null)
    {
        using var document = new PdfDocument();
        document.Info.Title = title;
        var parts = rows.Chunk(summary is null ? 25 : 18).ToList();
        if (parts.Count == 0)
            parts.Add([]);
        for (var index = 0; index < parts.Count; index++)
        {
            var page = document.AddPage();
            page.Size = PdfSharp.PageSize.A4;
            using var graphics = XGraphics.FromPdfPage(page);
            Mark(graphics, 40, 32, 36);
            Text(graphics, pharmacy, 87, 42, 468, 12, true, Ink);
            graphics.DrawLine(new XPen(XColor.FromArgb(197, 216, 207)), 40, 80, 555, 80);
            Text(graphics, title, 40, 94, 515, 23, true, Ink);
            var y = 133d;
            foreach (var detail in details.Where(detail => !string.IsNullOrWhiteSpace(detail)))
            {
                foreach (var line in Wrap(graphics, detail, 515, 9))
                {
                    Text(graphics, line, 40, y, 515, 9, brush: Slate);
                    y += 13;
                }
            }
            y += 14;
            graphics.DrawRectangle(PaleGreen, 40, y - 4, widths.Sum(), 22);
            Row(graphics, headings, widths, y, true, numericFrom);
            y += 24;
            foreach (var row in parts[index])
            {
                Row(graphics, row, widths, y, false, numericFrom);
                graphics.DrawLine(XPens.LightGray, 40, y + 15, 40 + widths.Sum(), y + 15);
                y += 21;
            }
            if (index == parts.Count - 1 && summary is not null)
            {
                y += 12;
                graphics.DrawRectangle(PaleGreen, 305, y, 250, 16 * summary.Length + 14);
                for (var i = 0; i < summary.Length; i++)
                {
                    Text(graphics, summary[i], 317, y + 7 + i * 16, 226, i == 0 ? 11 : 9, i == 0, Ink, right: true);
                }
            }
            if (index == parts.Count - 1 && !string.IsNullOrWhiteSpace(note))
            {
                var noteY = 768d;
                foreach (var line in Wrap(graphics, note, 515, 8))
                {
                    Text(graphics, line, 40, noteY, 515, 8, brush: Slate);
                    noteY += 11;
                }
            }
            Text(graphics, $"Page {index + 1} / {parts.Count}", 40, 805, 515, 8, brush: Slate, right: true);
        }
        return Save(document);
    }

    private static void Row(XGraphics graphics, string[] row, int[] widths, double y, bool bold, int numericFrom)
    {
        var x = 40;
        for (var index = 0; index < row.Length; index++)
        {
            Text(graphics, row[index], x + 4, y, widths[index] - 8, bold ? 8.5 : 9, bold,
                bold ? Emerald : Ink, index >= numericFrom);
            x += widths[index];
        }
    }

    private static void Mark(XGraphics graphics, double x, double y, double size, bool monochrome = false)
    {
        XPoint P(double dx, double dy) => new(x + dx * size / 64, y + dy * size / 64);
        var radius = size * 15 / 64;
        graphics.DrawRoundedRectangle(monochrome ? XBrushes.Black : Emerald, x, y, size, size, radius, radius);
        graphics.DrawPolygon(XBrushes.White,
            [P(14, 47), P(14, 17), P(21, 17), P(36, 36), P(36, 17), P(43, 17), P(43, 47),
                P(36, 47), P(21, 28), P(21, 47)], XFillMode.Winding);
        graphics.DrawPolygon(monochrome ? XBrushes.White : new XSolidBrush(XColor.FromArgb(110, 231, 183)),
            [P(48, 10), P(52, 10), P(52, 15), P(57, 15), P(57, 19), P(52, 19),
                P(52, 24), P(48, 24), P(48, 19), P(43, 19), P(43, 15), P(48, 15)], XFillMode.Winding);
    }

    private static IEnumerable<string> Wrap(XGraphics graphics, string text, double width, double size)
    {
        var font = new XFont("Arial", size);
        var line = "";
        foreach (var word in text.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && graphics.MeasureString(candidate, font).Width > width)
            {
                yield return line;
                line = word;
            }
            else
                line = candidate;
        }
        if (line.Length > 0)
            yield return line;
    }

    private static void Text(XGraphics graphics, string text, double x, double y, double width, double size,
        bool bold = false, XBrush? brush = null, bool right = false)
    {
        var font = new XFont("Arial", size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);
        text = text.Replace('\r', ' ').Replace('\n', ' ');
        if (graphics.MeasureString(text, font).Width > width)
        {
            while (text.Length > 0 && graphics.MeasureString(text + "…", font).Width > width)
                text = text[..^1];
            text += "…";
        }
        graphics.DrawString(text, font, brush ?? XBrushes.Black, new XRect(x, y, width, size + 6),
            right ? XStringFormats.TopRight : XStringFormats.TopLeft);
    }

    private static byte[] Save(PdfDocument document)
    {
        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }
}
