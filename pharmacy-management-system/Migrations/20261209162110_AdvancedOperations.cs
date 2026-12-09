using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_management_system.Migrations
{
    /// <inheritdoc />
    public partial class AdvancedOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Depenses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Libelle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Categorie = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Montant = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmployeId = table.Column<int>(type: "int", nullable: false),
                    Employe = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Annulation = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotifAnnulation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Depenses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Factures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdVente = table.Column<int>(type: "int", nullable: false),
                    Client = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Emission = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Montant = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EmployeId = table.Column<int>(type: "int", nullable: false),
                    Instantane = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Factures", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JournalAudit",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmployeId = table.Column<int>(type: "int", nullable: true),
                    Employe = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    Cible = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Requete = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JournalAudit", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MouvementsStock",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdLot = table.Column<int>(type: "int", nullable: false),
                    Produit = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Lot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Reference = table.Column<int>(type: "int", nullable: false),
                    Quantite = table.Column<int>(type: "int", nullable: false),
                    StockApres = table.Column<int>(type: "int", nullable: true),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmployeId = table.Column<int>(type: "int", nullable: true),
                    Employe = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Historique = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MouvementsStock", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NotificationsLues",
                columns: table => new
                {
                    EmployeId = table.Column<int>(type: "int", nullable: false),
                    Cle = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationsLues", x => new { x.EmployeId, x.Cle });
                });

            migrationBuilder.CreateTable(
                name: "Parametres",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Nom = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Adresse = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Telephone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Courriel = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    IdentifiantFiscal = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    PiedFacture = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Parametres", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RetoursVente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdVente = table.Column<int>(type: "int", nullable: false),
                    IdLigneVente = table.Column<int>(type: "int", nullable: false),
                    IdLot = table.Column<int>(type: "int", nullable: false),
                    Produit = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Lot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Quantite = table.Column<int>(type: "int", nullable: false),
                    Avoir = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Remboursement = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Motif = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmployeId = table.Column<int>(type: "int", nullable: false),
                    Employe = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetoursVente", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sauvegardes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Fichier = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Statut = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    EmployeId = table.Column<int>(type: "int", nullable: false),
                    Employe = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sauvegardes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SessionsInventaire",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Libelle = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Statut = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Ouverture = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Cloture = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AuteurId = table.Column<int>(type: "int", nullable: false),
                    Auteur = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ValidateurId = table.Column<int>(type: "int", nullable: true),
                    Validateur = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionsInventaire", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ComptagesStock",
                columns: table => new
                {
                    SessionInventaireId = table.Column<int>(type: "int", nullable: false),
                    IdLot = table.Column<int>(type: "int", nullable: false),
                    Produit = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Lot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DernierMouvement = table.Column<long>(type: "bigint", nullable: false),
                    Attendu = table.Column<int>(type: "int", nullable: false),
                    Compte = table.Column<int>(type: "int", nullable: true),
                    CompteurId = table.Column<int>(type: "int", nullable: true),
                    Compteur = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComptagesStock", x => new { x.SessionInventaireId, x.IdLot });
                    table.ForeignKey(
                        name: "FK_ComptagesStock_SessionsInventaire_SessionInventaireId",
                        column: x => x.SessionInventaireId,
                        principalTable: "SessionsInventaire",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Depenses_Date",
                table: "Depenses",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_Factures_IdVente",
                table: "Factures",
                column: "IdVente",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JournalAudit_DateUtc",
                table: "JournalAudit",
                column: "DateUtc");

            migrationBuilder.CreateIndex(
                name: "IX_MouvementsStock_IdLot_Id",
                table: "MouvementsStock",
                columns: new[] { "IdLot", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_RetoursVente_IdLigneVente",
                table: "RetoursVente",
                column: "IdLigneVente");

            migrationBuilder.CreateIndex(
                name: "IX_RetoursVente_IdVente",
                table: "RetoursVente",
                column: "IdVente");

            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER dbo.TR_JournalAudit_AjoutSeul ON dbo.JournalAudit
                    INSTEAD OF UPDATE, DELETE AS
                    BEGIN
                        SET NOCOUNT ON;
                        THROW 50001, ''Le journal est en ajout seul.'', 1;
                    END;');

                INSERT INTO dbo.MouvementsStock
                    (IdLot, Produit, Lot, Type, Reference, Quantite, StockApres, Date, EmployeId, Employe, Historique)
                SELECT l.IdLot, LEFT(m.Nom, 160), LEFT(l.NumeroLot, 100), N'Vente', v.IdVente,
                       -lv.Quantite, NULL, v.DateVente, v.IdUtilisateur, LEFT(CONCAT(u.Prenom, N' ',u.Nom), 200), 1
                FROM dbo.LignesVente lv
                JOIN dbo.Ventes v ON v.IdVente = lv.IdVente
                JOIN dbo.Lots l ON l.IdLot = lv.IdLot
                JOIN dbo.Medicaments m ON m.IdMedicament = l.IdMedicament
                JOIN dbo.Utilisateurs u ON u.IdUtilisateur = v.IdUtilisateur
                WHERE v.Statut = N'Valide'
                UNION ALL
                SELECT l.IdLot, LEFT(m.Nom, 160), LEFT(l.NumeroLot, 100), N'Approvisionnement', a.IdApprovisionnement,
                       la.Quantite, NULL, a.DateApprovisionnement, a.IdUtilisateur, LEFT(CONCAT(u.Prenom, N' ',u.Nom), 200), 1
                FROM dbo.LignesApprovisionnement la
                JOIN dbo.Approvisionnements a ON a.IdApprovisionnement = la.IdApprovisionnement
                JOIN dbo.Lots l ON l.IdLot = la.IdLot
                JOIN dbo.Medicaments m ON m.IdMedicament = l.IdMedicament
                JOIN dbo.Utilisateurs u ON u.IdUtilisateur = a.IdUtilisateur
                WHERE a.Statut = N'Valide';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS dbo.TR_JournalAudit_AjoutSeul;");
            migrationBuilder.DropTable(
                name: "ComptagesStock");

            migrationBuilder.DropTable(
                name: "Depenses");

            migrationBuilder.DropTable(
                name: "Factures");

            migrationBuilder.DropTable(
                name: "JournalAudit");

            migrationBuilder.DropTable(
                name: "MouvementsStock");

            migrationBuilder.DropTable(
                name: "NotificationsLues");

            migrationBuilder.DropTable(
                name: "Parametres");

            migrationBuilder.DropTable(
                name: "RetoursVente");

            migrationBuilder.DropTable(
                name: "Sauvegardes");

            migrationBuilder.DropTable(
                name: "SessionsInventaire");
        }
    }
}
