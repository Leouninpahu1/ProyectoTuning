using Microsoft.EntityFrameworkCore;
using Turning.Application.Interfaces;
using Turning.Domain.Entities;

namespace Turning.Infrastructure.Persistence;

/// <summary>Inicializa la encuesta y, sólo en Development, cuentas locales utilizables.</summary>
public static class TurningDbSeeder
{
    public static async Task SeedAsync(
        TurningDbContext db,
        IPasswordHasherService passwordHasher,
        string? demoPassword,
        CancellationToken ct = default)
    {
        await SurveyDefinitionSeeder.EnsureDefaultAsync(db, ct);
        if (string.IsNullOrWhiteSpace(demoPassword)) return;

        await EnsureDemoUserAsync(db, passwordHasher, "admin@turning.local", "Administrador Demo", "Administrator", demoPassword, ct);
        await EnsureDemoUserAsync(db, passwordHasher, "researcher@turning.local", "Investigador Demo", "Researcher", demoPassword, ct);
        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureDemoUserAsync(
        TurningDbContext db, IPasswordHasherService passwordHasher,
        string email, string name, string role, string demoPassword, CancellationToken ct)
    {
        var normalizedEmail = UserAccount.NormalizeEmail(email);
        var user = await db.UserAccounts.SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);
        if (user is null)
        {
            user = UserAccount.Create(email, name, "pending", role);
            user.UpdatePasswordHash(passwordHasher.HashPassword(user, demoPassword));
            db.UserAccounts.Add(user);
        }
        else if (!passwordHasher.VerifyPassword(user, demoPassword))
        {
            // Las cuentas demo reservadas usan la contraseña configurada para este entorno.
            user.UpdatePasswordHash(passwordHasher.HashPassword(user, demoPassword));
        }
    }
}
