using Microsoft.EntityFrameworkCore;

namespace Taxico.Controllers;

// Extension used by RidesController to avoid duplicate query logic
internal static class DriverQueryExtensions
{
    internal static async Task<Guid> FindDriverIdByUserAsync(
        this Taxico.Data.TaxicoDbContext db, Guid userId, CancellationToken ct)
    {
        var id = await db.Drivers
            .Where(d => d.UserId == userId)
            .Select(d => d.Id)
            .FirstOrDefaultAsync(ct);
        if (id == Guid.Empty)
            throw new UnauthorizedAccessException("Şoför kaydı bulunamadı.");
        return id;
    }
}
