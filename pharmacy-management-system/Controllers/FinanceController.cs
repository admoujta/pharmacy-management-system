using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pharmacy_management_system.Services;

namespace pharmacy_management_system.Controllers;

[Authorize(Policy = "AdminOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class FinanceController(FinancialReports reports) : Controller
{
    public async Task<IActionResult> Index(DateTime? debut, DateTime? fin, string? format)
    {
        var today = DateTime.Today;
        FinanceReport report;
        try
        {
            if (!ModelState.IsValid)
                throw new InvalidOperationException("Indiquez deux dates valides.");
            report = await reports.ChargerAsync(debut ?? new DateTime(today.Year, today.Month, 1), fin ?? today);
        }
        catch (InvalidOperationException ex)
        {
            if (format is not null)
                return BadRequest(ex.Message);
            ModelState.AddModelError("", ex.Message);
            report = await reports.ChargerAsync(today, today);
        }

        var filename = $"Rapport-{report.Debut:yyyyMMdd}-{report.Fin:yyyyMMdd}";
        return format switch
        {
            "pdf" => File(FinanceExports.Pdf(report), "application/pdf", filename + ".pdf"),
            "csv" => File(FinanceExports.Csv(report), "text/csv; charset=utf-8", filename + ".csv"),
            "xlsx" => File(FinanceExports.Excel(report), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", filename + ".xlsx"),
            null => View(report),
            _ => NotFound()
        };
    }
}
