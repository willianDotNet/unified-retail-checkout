using UnifiedCheckout.Api.Domain;

namespace UnifiedCheckout.Api.Infrastructure;

public static class DbInitializer
{
    public static void Seed(CheckoutDbContext db)
    {
        if (db.Stores.Any())
        {
            return;
        }

        var stores = new List<Store>
        {
            new() { Id = "SP-PAULISTA", Name = "Loja Paulista", City = "São Paulo", SupportsWebPickup = true, SupportsPos = true },
            new() { Id = "BH-SAVASSI", Name = "Loja Savassi", City = "Belo Horizonte", SupportsWebPickup = true, SupportsPos = true },
            new() { Id = "WEB-CD", Name = "CD Central Web", City = "Jundiaí", SupportsWebPickup = false, SupportsPos = false }
        };

        var products = new List<Product>
        {
            new() { Sku = "MRD-FONE-01", Name = "Fone Bluetooth Meridiano Studio", Category = "Áudio", UnitPrice = 349.90m },
            new() { Sku = "MRD-TECL-02", Name = "Teclado Mecânico Compacto", Category = "Periféricos", UnitPrice = 289.00m },
            new() { Sku = "MRD-MOCH-03", Name = "Mochila Urbana Impermeável", Category = "Acessórios", UnitPrice = 219.50m },
            new() { Sku = "MRD-GARR-04", Name = "Garrafa Térmica Inox 750ml", Category = "Lifestyle", UnitPrice = 89.90m },
            new() { Sku = "MRD-LAMP-05", Name = "Luminária LED Mesa Touch", Category = "Casa & Escritório", UnitPrice = 159.00m },
            new() { Sku = "MRD-CADE-06", Name = "Cadeira Ergonômica Mesh (Exclusivo Web)", Category = "Mobiliário", UnitPrice = 890.00m }
        };

        var inventories = new List<StoreInventory>
        {
            // Loja Paulista
            new() { StoreId = "SP-PAULISTA", Sku = "MRD-FONE-01", AvailableQuantity = 12, WebEnabled = true, PosEnabled = true },
            new() { StoreId = "SP-PAULISTA", Sku = "MRD-TECL-02", AvailableQuantity = 8, WebEnabled = true, PosEnabled = true },
            new() { StoreId = "SP-PAULISTA", Sku = "MRD-MOCH-03", AvailableQuantity = 15, WebEnabled = true, PosEnabled = true },
            new() { StoreId = "SP-PAULISTA", Sku = "MRD-GARR-04", AvailableQuantity = 25, WebEnabled = true, PosEnabled = true },
            new() { StoreId = "SP-PAULISTA", Sku = "MRD-LAMP-05", AvailableQuantity = 5, WebEnabled = false, PosEnabled = true }, // POS-only in store
            new() { StoreId = "SP-PAULISTA", Sku = "MRD-CADE-06", AvailableQuantity = 4, WebEnabled = true, PosEnabled = false }, // Web-only

            // Loja Savassi
            new() { StoreId = "BH-SAVASSI", Sku = "MRD-FONE-01", AvailableQuantity = 7, WebEnabled = true, PosEnabled = true },
            new() { StoreId = "BH-SAVASSI", Sku = "MRD-TECL-02", AvailableQuantity = 6, WebEnabled = true, PosEnabled = true },
            new() { StoreId = "BH-SAVASSI", Sku = "MRD-MOCH-03", AvailableQuantity = 10, WebEnabled = true, PosEnabled = true },
            new() { StoreId = "BH-SAVASSI", Sku = "MRD-GARR-04", AvailableQuantity = 18, WebEnabled = true, PosEnabled = true },
            new() { StoreId = "BH-SAVASSI", Sku = "MRD-LAMP-05", AvailableQuantity = 9, WebEnabled = true, PosEnabled = true },

            // CD Central Web
            new() { StoreId = "WEB-CD", Sku = "MRD-FONE-01", AvailableQuantity = 40, WebEnabled = true, PosEnabled = false },
            new() { StoreId = "WEB-CD", Sku = "MRD-TECL-02", AvailableQuantity = 30, WebEnabled = true, PosEnabled = false },
            new() { StoreId = "WEB-CD", Sku = "MRD-MOCH-03", AvailableQuantity = 50, WebEnabled = true, PosEnabled = false },
            new() { StoreId = "WEB-CD", Sku = "MRD-GARR-04", AvailableQuantity = 80, WebEnabled = true, PosEnabled = false },
            new() { StoreId = "WEB-CD", Sku = "MRD-LAMP-05", AvailableQuantity = 22, WebEnabled = true, PosEnabled = false },
            new() { StoreId = "WEB-CD", Sku = "MRD-CADE-06", AvailableQuantity = 14, WebEnabled = true, PosEnabled = false }
        };

        db.Stores.AddRange(stores);
        db.Products.AddRange(products);
        db.StoreInventories.AddRange(inventories);
        db.SaveChanges();
    }
}
