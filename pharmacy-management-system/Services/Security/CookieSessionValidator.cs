using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;

namespace pharmacy_management_system.Services.Security;

public sealed class CookieSessionValidator : CookieAuthenticationEvents
{
    private readonly ApplicationDbContext _context;

    public CookieSessionValidator(ApplicationDbContext context)
    {
        _context = context;
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var idClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var stamp = context.Principal?.FindFirstValue(ClaimTypes.Sid);

        if (!int.TryParse(idClaim, out var id) || string.IsNullOrWhiteSpace(stamp))
        {
            await RejeterAsync(context);
            return;
        }

        var utilisateur = await _context.Utilisateurs
            .AsNoTracking()
            .Include(u => u.Role)
            .SingleOrDefaultAsync(u => u.IdUtilisateur == id);

        if (utilisateur is null || !utilisateur.EstActif() ||
            !string.Equals(utilisateur.SecurityStamp, stamp, StringComparison.Ordinal) ||
            !context.Principal!.IsInRole(utilisateur.Role.NomRole))
        {
            await RejeterAsync(context);
        }
    }

    private static async Task RejeterAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
