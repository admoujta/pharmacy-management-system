using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services;

public sealed class DatabaseBackups(ApplicationDbContext db, IConfiguration config, IWebHostEnvironment environment,
    ILogger<DatabaseBackups> logger)
{
    public bool Configured => !string.IsNullOrWhiteSpace(config["Backup:Directory"]);

    public async Task<bool> RunAsync(EmployeOperation employee)
    {
        var directory = config["Backup:Directory"];
        if (string.IsNullOrWhiteSpace(directory) || !Path.IsPathFullyQualified(directory) || directory.StartsWith(@"\\"))
            throw new InvalidOperationException("Configurez un répertoire local absolu pour les sauvegardes.");

        directory = Path.GetFullPath(directory);
        if (Inside(directory, environment.ContentRootPath) ||
            (!string.IsNullOrWhiteSpace(environment.WebRootPath) && Inside(directory, environment.WebRootPath)))
            throw new InvalidOperationException("Le répertoire de sauvegarde doit être extérieur au répertoire de l’application.");

        var settings = new SqlConnectionStringBuilder(db.Database.GetConnectionString()) { Pooling = false };
        await using var connection = new SqlConnection(settings.ConnectionString);
        await connection.OpenAsync();
        await using var gate = connection.CreateCommand();
        gate.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'PharmacieNova_Backup', @LockMode = 'Exclusive',
                @LockOwner = 'Session', @LockTimeout = 0;
            SELECT @result;
            """;
        if ((int)(await gate.ExecuteScalarAsync())! < 0)
            throw new InvalidOperationException("Une sauvegarde est déjà en cours.");

        var run = new Sauvegarde
        {
            Date = DateTime.Now, Fichier = $"Nova-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.bak",
            Statut = "En cours", EmployeId = employee.Id, Employe = employee.NomJournal
        };
        db.Sauvegardes.Add(run);
        await db.SaveChangesAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 600;
            command.CommandText = """
                BACKUP DATABASE @database TO DISK = @file WITH COPY_ONLY, CHECKSUM;
                RESTORE VERIFYONLY FROM DISK = @file WITH CHECKSUM;
                """;
            command.Parameters.AddWithValue("@database", connection.Database);
            command.Parameters.AddWithValue("@file", Path.Combine(directory, run.Fichier));
            await command.ExecuteNonQueryAsync();
            run.Statut = "Vérifiée";
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "Échec de la sauvegarde SQL {BackupId}", run.Id);
            run.Statut = "Échec";
        }
        await db.SaveChangesAsync();
        return run.Statut == "Vérifiée";
    }

    private static bool Inside(string directory, string root)
    {
        var relative = Path.GetRelativePath(root, directory);
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
}
