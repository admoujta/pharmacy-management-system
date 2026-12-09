using System.IO.Compression;
using System.Text;
using pharmacy_management_system.Models;
using pharmacy_management_system.Services;
using Xunit;

namespace pharmacy_management_system.Tests;

public sealed class AdvancedOperationsTests
{
    [Fact]
    public void FefoSplitsQuantityByExpiryThenLotId()
    {
        var today = new DateTime(2026, 12, 9);
        Lot[] lots =
        [
            new() { IdLot = 4, DatePeremption = today.AddDays(2), QuantiteStock = 7 },
            new() { IdLot = 1, DatePeremption = today.AddDays(-1), QuantiteStock = 50 },
            new() { IdLot = 3, DatePeremption = today, QuantiteStock = 2 },
            new() { IdLot = 2, DatePeremption = today, QuantiteStock = 3 }
        ];
        var rows = FefoAllocator.Allouer(lots, 6, today);
        Assert.Equal(new[] { (2, 3), (3, 2), (4, 1) }, rows.Select(row => (row.Lot.IdLot, row.Quantite)));
        Assert.Throws<InvalidOperationException>(() => FefoAllocator.Allouer(lots, 13, today));
    }

    [Theory]
    [InlineData(40, 0)]
    [InlineData(85, 35)]
    [InlineData(100, 50)]
    public void RefundUsesCreditAgainstUnpaidBalanceFirst(int paid, int expected)
    {
        var sale = new SaleBalance(100m, paid, 0m, 0m);
        Assert.Equal(expected, sale.Rembourser(50m));
    }

    [Fact]
    public void CsvEscapesFormulaCellsAndExcelProducesWorkbook()
    {
        Assert.Equal("\"'=SUM(A1:A2)\"", FinanceExports.CsvCell("=SUM(A1:A2)"));
        Assert.Equal("\"-12,50\"", FinanceExports.CsvCell("-12,50"));
        var day = new FinanceDay(new DateTime(2026, 12, 9), 1, 44.25m, 0m, 20.50m, 0m, 1m);
        var report = new FinanceReport(day.Date, day.Date, [day], day, 23.75m, [], []);
        Assert.Contains("44,25", Encoding.UTF8.GetString(FinanceExports.Csv(report)));
        using var archive = new ZipArchive(new MemoryStream(FinanceExports.Excel(report)));
        Assert.NotNull(archive.GetEntry("xl/workbook.xml"));
    }
}
