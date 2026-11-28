using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedJewelry : Migration
    {
        private const string At = "2026-11-28 12:00:00.000000";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            InsertCategory("11111111-1111-4111-8111-111111111111", "Rings", "rings", "Bands, signets, and solitaires.");
            InsertCategory("22222222-2222-4222-8222-222222222222", "Necklaces", "necklaces", "Chains and pendants.");
            InsertCategory("33333333-3333-4333-8333-333333333333", "Earrings", "earrings", "Studs, hoops, and drops.");
            InsertCategory("44444444-4444-4444-8444-444444444444", "Bracelets", "bracelets", "Cuffs and line bracelets.");

            InsertPiece(
                "10000000-0000-4000-8000-000000000001",
                "11111111-1111-4111-8111-111111111111",
                "Solitaire ring",
                "solitaire-ring",
                "A single round stone in a four-prong gold setting.",
                "20000000-0000-4000-8000-000000000001",
                "LM-SOL-001",
                "Solitaire",
                890.00m,
                8,
                "30000000-0000-4000-8000-000000000001",
                "40000000-0000-4000-8000-000000000001",
                "https://images.unsplash.com/photo-1605100804763-247f67b3557e?auto=format&fit=crop&w=900&q=80");
            InsertPiece(
                "10000000-0000-4000-8000-000000000002",
                "11111111-1111-4111-8111-111111111111",
                "Plain gold band",
                "plain-gold-band",
                "A polished yellow-gold band with a smooth inner edge.",
                "20000000-0000-4000-8000-000000000002",
                "LM-BAND-001",
                "Plain band",
                240.00m,
                12,
                "30000000-0000-4000-8000-000000000002",
                "40000000-0000-4000-8000-000000000002",
                "https://images.unsplash.com/photo-1603561591411-07134e71a2a9?auto=format&fit=crop&w=900&q=80");
            InsertPiece(
                "10000000-0000-4000-8000-000000000003",
                "22222222-2222-4222-8222-222222222222",
                "Pearl pendant",
                "pearl-pendant",
                "A single pearl on a fine gold chain.",
                "20000000-0000-4000-8000-000000000003",
                "LM-PEND-001",
                "Pearl pendant",
                420.00m,
                7,
                "30000000-0000-4000-8000-000000000003",
                "40000000-0000-4000-8000-000000000003",
                "https://images.unsplash.com/photo-1599643478518-a784e5dc4c8f?auto=format&fit=crop&w=900&q=80");
            InsertPiece(
                "10000000-0000-4000-8000-000000000004",
                "22222222-2222-4222-8222-222222222222",
                "Fine chain",
                "fine-chain",
                "A light gold chain worn on its own or with a pendant.",
                "20000000-0000-4000-8000-000000000004",
                "LM-CHN-001",
                "Fine chain",
                180.00m,
                15,
                "30000000-0000-4000-8000-000000000004",
                "40000000-0000-4000-8000-000000000004",
                "https://images.unsplash.com/photo-1515562141207-7a88fb7ce338?auto=format&fit=crop&w=900&q=80");
            InsertPiece(
                "10000000-0000-4000-8000-000000000005",
                "33333333-3333-4333-8333-333333333333",
                "Drop earrings",
                "drop-earrings",
                "A pair of gold drops that sit just below the lobe.",
                "20000000-0000-4000-8000-000000000005",
                "LM-DROP-001",
                "Drop pair",
                260.00m,
                10,
                "30000000-0000-4000-8000-000000000005",
                "40000000-0000-4000-8000-000000000005",
                "https://images.unsplash.com/photo-1535632066927-ab7c9ab60908?auto=format&fit=crop&w=900&q=80");
            InsertPiece(
                "10000000-0000-4000-8000-000000000006",
                "33333333-3333-4333-8333-333333333333",
                "Hoop earrings",
                "hoop-earrings",
                "Small polished hoops with a hinged clasp.",
                "20000000-0000-4000-8000-000000000006",
                "LM-HOOP-001",
                "Hoop pair",
                195.00m,
                9,
                "30000000-0000-4000-8000-000000000006",
                "40000000-0000-4000-8000-000000000006",
                "https://images.unsplash.com/photo-1630019852942-f89202989a59?auto=format&fit=crop&w=900&q=80");
            InsertPiece(
                "10000000-0000-4000-8000-000000000007",
                "44444444-4444-4444-8444-444444444444",
                "Cuff bracelet",
                "cuff-bracelet",
                "An open gold cuff with a brushed outer face.",
                "20000000-0000-4000-8000-000000000007",
                "LM-CUFF-001",
                "Cuff",
                310.00m,
                6,
                "30000000-0000-4000-8000-000000000007",
                "40000000-0000-4000-8000-000000000007",
                "https://images.unsplash.com/photo-1611591437281-460bfbe1220a?auto=format&fit=crop&w=900&q=80");
            InsertPiece(
                "10000000-0000-4000-8000-000000000008",
                "44444444-4444-4444-8444-444444444444",
                "Line bracelet",
                "line-bracelet",
                "A slim bracelet set with a single row of stones.",
                "20000000-0000-4000-8000-000000000008",
                "LM-LINE-001",
                "Line bracelet",
                640.00m,
                5,
                "30000000-0000-4000-8000-000000000008",
                "40000000-0000-4000-8000-000000000008",
                "https://images.unsplash.com/photo-1573408301185-9146fe634ad0?auto=format&fit=crop&w=900&q=80");

            void InsertCategory(string id, string name, string slug, string description)
            {
                migrationBuilder.Sql($"""
                    INSERT INTO Categories (Id, Name, Slug, Description, ParentCategoryId, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, Version)
                    SELECT '{id}', '{name}', '{slug}', '{description}', NULL, 0, NULL, '{At}', NULL, 1
                    FROM DUAL
                    WHERE NOT EXISTS (SELECT 1 FROM Categories WHERE Id = '{id}' OR Slug = '{slug}');
                    """);
            }

            void InsertPiece(
                string productId,
                string categoryId,
                string name,
                string slug,
                string description,
                string variantId,
                string sku,
                string variantName,
                decimal price,
                int quantity,
                string imageId,
                string inventoryId,
                string imageUrl)
            {
                migrationBuilder.Sql($"""
                    INSERT INTO Products (Id, Name, Slug, Description, MetadataJson, CategoryId, Status, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, Version)
                    SELECT '{productId}', '{name}', '{slug}', '{description}', NULL, '{categoryId}', 'Active', 0, NULL, '{At}', NULL, 1
                    FROM DUAL
                    WHERE EXISTS (SELECT 1 FROM Categories WHERE Id = '{categoryId}')
                      AND NOT EXISTS (SELECT 1 FROM Products WHERE Id = '{productId}' OR Slug = '{slug}');
                    """);

                migrationBuilder.Sql($"""
                    INSERT INTO ProductVariants (Id, ProductId, Sku, Name, IsActive, CreatedAt, UpdatedAt, PriceAmount, PriceCurrency)
                    SELECT '{variantId}', '{productId}', '{sku}', '{variantName}', 1, '{At}', NULL, {price:0.00}, 'USD'
                    FROM DUAL
                    WHERE EXISTS (SELECT 1 FROM Products WHERE Id = '{productId}')
                      AND NOT EXISTS (SELECT 1 FROM ProductVariants WHERE Id = '{variantId}' OR Sku = '{sku}');
                    """);

                migrationBuilder.Sql($"""
                    INSERT INTO ProductImages (Id, ProductId, Url, AltText, SortOrder, IsPrimary)
                    SELECT '{imageId}', '{productId}', '{imageUrl}', '{name}', 0, 1
                    FROM DUAL
                    WHERE EXISTS (SELECT 1 FROM Products WHERE Id = '{productId}')
                      AND NOT EXISTS (SELECT 1 FROM ProductImages WHERE Id = '{imageId}');
                    """);

                migrationBuilder.Sql($"""
                    INSERT INTO Inventories (Id, VariantId, Quantity, ReservedQuantity, Version, UpdatedAt)
                    SELECT '{inventoryId}', '{variantId}', {quantity}, 0, 1, '{At}'
                    FROM DUAL
                    WHERE EXISTS (SELECT 1 FROM ProductVariants WHERE Id = '{variantId}')
                      AND NOT EXISTS (SELECT 1 FROM Inventories WHERE Id = '{inventoryId}' OR VariantId = '{variantId}');
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM StockReservations WHERE VariantId IN (
                    '20000000-0000-4000-8000-000000000001',
                    '20000000-0000-4000-8000-000000000002',
                    '20000000-0000-4000-8000-000000000003',
                    '20000000-0000-4000-8000-000000000004',
                    '20000000-0000-4000-8000-000000000005',
                    '20000000-0000-4000-8000-000000000006',
                    '20000000-0000-4000-8000-000000000007',
                    '20000000-0000-4000-8000-000000000008');
                DELETE FROM Inventories WHERE Id IN (
                    '40000000-0000-4000-8000-000000000001',
                    '40000000-0000-4000-8000-000000000002',
                    '40000000-0000-4000-8000-000000000003',
                    '40000000-0000-4000-8000-000000000004',
                    '40000000-0000-4000-8000-000000000005',
                    '40000000-0000-4000-8000-000000000006',
                    '40000000-0000-4000-8000-000000000007',
                    '40000000-0000-4000-8000-000000000008');
                DELETE FROM ProductImages WHERE Id IN (
                    '30000000-0000-4000-8000-000000000001',
                    '30000000-0000-4000-8000-000000000002',
                    '30000000-0000-4000-8000-000000000003',
                    '30000000-0000-4000-8000-000000000004',
                    '30000000-0000-4000-8000-000000000005',
                    '30000000-0000-4000-8000-000000000006',
                    '30000000-0000-4000-8000-000000000007',
                    '30000000-0000-4000-8000-000000000008');
                DELETE FROM ProductVariants WHERE Id IN (
                    '20000000-0000-4000-8000-000000000001',
                    '20000000-0000-4000-8000-000000000002',
                    '20000000-0000-4000-8000-000000000003',
                    '20000000-0000-4000-8000-000000000004',
                    '20000000-0000-4000-8000-000000000005',
                    '20000000-0000-4000-8000-000000000006',
                    '20000000-0000-4000-8000-000000000007',
                    '20000000-0000-4000-8000-000000000008');
                DELETE FROM Products WHERE Id IN (
                    '10000000-0000-4000-8000-000000000001',
                    '10000000-0000-4000-8000-000000000002',
                    '10000000-0000-4000-8000-000000000003',
                    '10000000-0000-4000-8000-000000000004',
                    '10000000-0000-4000-8000-000000000005',
                    '10000000-0000-4000-8000-000000000006',
                    '10000000-0000-4000-8000-000000000007',
                    '10000000-0000-4000-8000-000000000008');
                DELETE FROM Categories WHERE Id IN (
                    '11111111-1111-4111-8111-111111111111',
                    '22222222-2222-4222-8222-222222222222',
                    '33333333-3333-4333-8333-333333333333',
                    '44444444-4444-4444-8444-444444444444');
                """);
        }
    }
}
