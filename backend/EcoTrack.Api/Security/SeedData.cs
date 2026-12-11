using EcoTrack.Api.Data;
using EcoTrack.Api.Models;
using EcoTrack.Core.Domain;
using EcoTrack.Core.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EcoTrack.Api.Security;

public static class SeedData
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        using var scope = services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (database.Database.IsNpgsql())
            await database.Database.ExecuteSqlRawAsync("CREATE EXTENSION IF NOT EXISTS citext;");
        await database.Database.EnsureCreatedAsync();
        if (database.Database.IsSqlite())
        {
            await EnsureRequestColumnsAsync(database);
            await EnsureCollectionMaterialRulesTableAsync(database);
            await EnsureEcoPointRulesTableAsync(database);
        }
        await SeedCollectionMaterialRulesAsync(database);
        await SeedEcoPointRulesAsync(database);

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await EnsureRoleAsync(roleManager, SystemRoles.Admin, Permissions.Admin);
        await EnsureRoleAsync(roleManager, SystemRoles.Vecino, Permissions.Vecino);
        await EnsureRoleAsync(roleManager, SystemRoles.Reciclador, Permissions.Reciclador);

        var adminEmail = Required(configuration, "BootstrapAdmin:Email");
        var adminPassword = Required(configuration, "BootstrapAdmin:Password");
        var adminName = configuration["BootstrapAdmin:DisplayName"] ?? "Administrador EcoTrack";
        await EnsureUserAsync(userManager, adminEmail, adminPassword, adminName, SystemRoles.Admin);

        if (environment.IsDevelopment())
        {
            await EnsureUserAsync(
                userManager,
                Required(configuration, "DemoUsers:ResidentEmail"),
                Required(configuration, "DemoUsers:ResidentPassword"),
                configuration["DemoUsers:ResidentName"] ?? "Vecino Demo",
                SystemRoles.Vecino);
            await EnsureUserAsync(
                userManager,
                Required(configuration, "DemoUsers:RecyclerEmail"),
                Required(configuration, "DemoUsers:RecyclerPassword"),
                configuration["DemoUsers:RecyclerName"] ?? "Reciclador Demo",
                SystemRoles.Reciclador);
        }

        if (!await database.CollectionRoutes.AnyAsync())
        {
            database.CollectionRoutes.Add(new CollectionRoute(
                "Ruta comunitaria de demostración",
                [
                    new RouteStop("Punto de reciclaje comunitario", "Av. Central 120 · Papel y cartón"),
                    new RouteStop("Familia Rivera", "Calle Los Pinos 24 · Plástico"),
                    new RouteStop("Centro vecinal", "Pasaje Las Flores 7 · Vidrio")
                ]));
            await database.SaveChangesAsync();
        }
    }

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Falta configurar {key}.");

    private static async Task EnsureRequestColumnsAsync(AppDbContext database)
    {
        await database.Database.OpenConnectionAsync();
        try
        {
            var columns = new HashSet<string>(StringComparer.Ordinal);
            await using (var command = database.Database.GetDbConnection().CreateCommand())
            {
                command.CommandText = "PRAGMA table_info('CollectionRequests');";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    columns.Add(reader.GetString(1));
            }

            if (!columns.Contains("Latitude"))
                await database.Database.ExecuteSqlRawAsync(
                    """ALTER TABLE "CollectionRequests" ADD COLUMN "Latitude" REAL NULL;""");
            if (!columns.Contains("Longitude"))
                await database.Database.ExecuteSqlRawAsync(
                    """ALTER TABLE "CollectionRequests" ADD COLUMN "Longitude" REAL NULL;""");
            if (!columns.Contains("EcoPointsAwarded"))
                await database.Database.ExecuteSqlRawAsync(
                    """ALTER TABLE "CollectionRequests" ADD COLUMN "EcoPointsAwarded" INTEGER NOT NULL DEFAULT 0;""");
        }
        finally
        {
            await database.Database.CloseConnectionAsync();
        }
    }

    private static async Task EnsureCollectionMaterialRulesTableAsync(AppDbContext database)
    {
        await database.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "CollectionMaterialRules" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CollectionMaterialRules" PRIMARY KEY AUTOINCREMENT,
                "Material" TEXT COLLATE NOCASE NOT NULL,
                "MinimumQuantityKg" TEXT NOT NULL,
                "MaximumQuantityKg" TEXT NOT NULL,
                "PreparationInstructions" TEXT NOT NULL,
                "IsActive" INTEGER NOT NULL
            );
            """);
        await database.Database.ExecuteSqlRawAsync(
            """
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_CollectionMaterialRules_Material"
                ON "CollectionMaterialRules" ("Material");
            """);
    }

    private static async Task SeedCollectionMaterialRulesAsync(AppDbContext database)
    {
        if (await database.CollectionMaterialRules.AnyAsync()) return;

        database.CollectionMaterialRules.AddRange(
            CollectionMaterialRule.Create("Plástico", 0.1m, 1000m, "Enjuagar y secar los envases."),
            CollectionMaterialRule.Create("Papel y cartón", 0.1m, 1000m, "Mantener seco y separar el cartón."),
            CollectionMaterialRule.Create("Vidrio", 0.1m, 1000m, "Entregar limpio; no mezclar con cerámica."),
            CollectionMaterialRule.Create("Metal", 0.1m, 1000m, "Vaciar y enjuagar latas y envases."),
            CollectionMaterialRule.Create("Electrónicos", 0.1m, 1000m, "No desarmar; indicar si contiene baterías."),
            CollectionMaterialRule.Create("Otro reciclable", 0.1m, 1000m, "Describe el material en la solicitud."));
        await database.SaveChangesAsync();
    }

    private static async Task EnsureEcoPointRulesTableAsync(AppDbContext database)
    {
        await database.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "EcoPointRules" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_EcoPointRules" PRIMARY KEY AUTOINCREMENT,
                "CollectionMaterialRuleId" INTEGER NOT NULL,
                "PointsPerKg" TEXT NOT NULL,
                "BonusThresholdKg" TEXT NULL,
                "BonusPoints" INTEGER NOT NULL,
                "IsActive" INTEGER NOT NULL,
                CONSTRAINT "FK_EcoPointRules_CollectionMaterialRules_CollectionMaterialRuleId"
                    FOREIGN KEY ("CollectionMaterialRuleId")
                    REFERENCES "CollectionMaterialRules" ("Id") ON DELETE CASCADE
            );
            """);
        await database.Database.ExecuteSqlRawAsync(
            """
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_EcoPointRules_CollectionMaterialRuleId"
                ON "EcoPointRules" ("CollectionMaterialRuleId");
            """);
    }

    private static async Task SeedEcoPointRulesAsync(AppDbContext database)
    {
        var existingMaterialRuleIds = (await database.EcoPointRules
            .Select(rule => rule.CollectionMaterialRuleId)
            .ToListAsync())
            .ToHashSet();
        var materialRules = await database.CollectionMaterialRules.ToListAsync();
        var missingRules = materialRules
            .Where(rule => !existingMaterialRuleIds.Contains(rule.Id))
            .Select(rule => EcoPointRule.Create(rule.Id, 1m, 10m, 5))
            .ToArray();
        if (missingRules.Length == 0) return;

        database.EcoPointRules.AddRange(missingRules);
        await database.SaveChangesAsync();
    }

    private static async Task EnsureRoleAsync(
        RoleManager<ApplicationRole> roleManager,
        string name,
        IEnumerable<string> permissions)
    {
        var role = await roleManager.FindByNameAsync(name);
        if (role is null)
        {
            role = new ApplicationRole(name);
            var created = await roleManager.CreateAsync(role);
            EnsureSucceeded(created, $"No se pudo crear el rol {name}");
        }

        var existingClaims = await roleManager.GetClaimsAsync(role);
        foreach (var permission in permissions)
        {
            if (existingClaims.Any(claim => claim.Type == "permission" && claim.Value == permission)) continue;
            var added = await roleManager.AddClaimAsync(role, new Claim("permission", permission));
            EnsureSucceeded(added, $"No se pudo asignar el permiso {permission} al rol {name}");
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string displayName,
        string roleName)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName
            };
            var created = await userManager.CreateAsync(user, password);
            EnsureSucceeded(created, $"No se pudo crear el usuario inicial {email}");
        }

        if (!await userManager.IsInRoleAsync(user, roleName))
        {
            var assigned = await userManager.AddToRoleAsync(user, roleName);
            EnsureSucceeded(assigned, $"No se pudo asignar el rol {roleName} a {email}");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"{message}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
