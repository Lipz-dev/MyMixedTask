using Microsoft.EntityFrameworkCore;

namespace AuthenticationAPI.Data;

public static class DataExtensions
{
    public static void MigrationDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider
                            .GetRequiredService<AuthContext>();
        dbContext.Database.Migrate();
    }
}