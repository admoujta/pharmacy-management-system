using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.Services;
using Xunit;

namespace pharmacy_management_system.Tests;

public sealed class BusinessRulesTests
{
    [Fact]
    public void LotPerimeNEstJamaisDisponible()
    {
        var lot = new Lot { DatePeremption = DateTime.Today.AddDays(-1), QuantiteStock = 10 };
        Assert.True(lot.EstPerime());
        Assert.False(lot.EstDisponible(1));
    }

    [Fact]
    public void LotRefuseStockInsuffisant()
    {
        var lot = new Lot { DatePeremption = DateTime.Today.AddDays(30), QuantiteStock = 2 };
        Assert.False(lot.EstDisponible(3));
        Assert.True(lot.EstDisponible(2));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void SeuilAlerteEstInclusif(int stock, bool attendu)
    {
        var medicament = new Medicament { SeuilAlerte = 5 };
        Assert.Equal(attendu, medicament.EstEnAlerte(stock));
    }

    [Fact]
    public void VenteCalculeLeTotalEtValide()
    {
        var vente = new Vente { Lignes = [new LigneVente { Quantite = 2, PrixUnitaire = 12.5m }] };
        vente.Valider();
        Assert.Equal(25m, vente.MontantTotal);
        Assert.Equal(new string(['V','a','l','i','d','e']), vente.Statut);
    }

    [Fact]
    public void VenteVideNePeutPasEtreValidee()
    {
        Assert.Throws<InvalidOperationException>(() => new Vente().Valider());
    }

    [Fact]
    public async Task AuthentificationRefuseCompteInactif()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new ApplicationDbContext(options);
        var role = new Role { NomRole = new string(['C','a','i','s','s','i','e','r']), Description = string.Empty };
        var user = new Utilisateur { Nom = new string(['N']), Prenom = new string(['P']),
            Email = new string(['a','@','b','.','c','o','m']), Telephone = string.Empty,
            Statut = new string(['I','n','a','c','t','i','f']), Role = role };
        var hasher = new PasswordHasher<Utilisateur>();
        user.PasswordHash = hasher.HashPassword(user, new string('A', 12));
        db.Add(user); await db.SaveChangesAsync();
        var service = new AuthService(db, hasher);
        Assert.Null(await service.AuthentifierAsync(user.Email, new string('A', 12)));
    }
}
