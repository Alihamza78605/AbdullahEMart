using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AbdullahEMart.Data;

/// <summary>
/// Design-time factory so `dotnet ef migrations add` can build the model
/// for SQL Server without a running database or the web host.
/// The connection string here is only a placeholder used to select the
/// SQL Server provider; no connection is opened while scaffolding.
/// Override with the ConnectionStrings__DefaultConnection environment variable.
/// </summary>
public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost,1433;Database=AbdullahEMartDb;User Id=sa;Password=YourStrongPassword123;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}
