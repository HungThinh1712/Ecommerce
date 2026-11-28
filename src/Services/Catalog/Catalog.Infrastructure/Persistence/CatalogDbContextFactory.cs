using Catalog.Infrastructure.Persistence;
using Microting.EntityFrameworkCore.MySql.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Catalog.Infrastructure.Persistence;

public sealed class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseMySql(
                "Server=localhost;Port=3306;Database=catalog;User=catalog;Password=catalog;",
                new MySqlServerVersion(new Version(8, 4, 0)))
            .Options;

        return new CatalogDbContext(options);
    }
}
