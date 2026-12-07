using Microsoft.EntityFrameworkCore;
using UnifiedCheckout.Api.Infrastructure;

namespace UnifiedCheckout.Tests;

internal static class TestDbFactory
{
    public static CheckoutDbContext CreateSeededDb(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<CheckoutDbContext>()
            .UseInMemoryDatabase(dbName ?? Guid.NewGuid().ToString("N"))
            .Options;

        var db = new CheckoutDbContext(options);
        db.Database.EnsureCreated();
        DbInitializer.Seed(db);
        return db;
    }
}
