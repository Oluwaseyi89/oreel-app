using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oreel.Catalog.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Reference data the storefront cannot work without: the four departments (with their
    /// option vocabulary and return windows) and their categories. Ids are fixed so later
    /// migrations and other environments can refer to them.
    /// </summary>
    public partial class SeedCatalogReferenceData : Migration
    {
        private static readonly DateTimeOffset SeededAt = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);

        private static readonly Guid Fashion = new("0193b5a0-0000-7000-8000-000000000001");
        private static readonly Guid Hair = new("0193b5a0-0000-7000-8000-000000000002");
        private static readonly Guid Beauty = new("0193b5a0-0000-7000-8000-000000000003");
        private static readonly Guid Fragrance = new("0193b5a0-0000-7000-8000-000000000004");

        private static readonly object[,] Departments =
        {
            // id, slug, label, tagline, silhouette, tone, color, size, details, returns window, returns note, order
            { Fashion, "fashion", "Fashion", "Dresses, tailoring, bags and shoes", "dress", "#C94F7C", "Colour", "Size", "Details & care", 30, "Free returns within 30 days", 1 },
            { Hair, "hair", "Hair", "HD lace wigs, bundles and hair care", "wig", "#3B2418", "Colour", "Length", "Details & care", 14, "Returns within 14 days if unworn, lace uncut", 2 },
            { Beauty, "beauty", "Beauty", "Makeup and skincare for every skin tone", "lipstick", "#B0203A", "Shade", "Size", "Ingredients & use", 30, "Sealed items return within 30 days", 3 },
            { Fragrance, "fragrance", "Fragrance", "Eaux de parfum, extraits and body mists", "perfume", "#D9A441", "Edition", "Volume", "Notes & wear", 30, "Sealed bottles return within 30 days", 4 },
        };

        private static readonly object[,] Categories =
        {
            // id suffix, slug, department, label, silhouette, tone, order
            { 1, "dresses", Fashion, "Dresses", "dress", "#C94F7C", 1 },
            { 2, "tops", Fashion, "Knits & Tops", "top", "#8E3B46", 2 },
            { 3, "outerwear", Fashion, "Outerwear", "jacket", "#5B3A29", 3 },
            { 4, "skirts", Fashion, "Skirts", "skirt", "#D9B99B", 4 },
            { 5, "trousers", Fashion, "Trousers", "trousers", "#6F7F64", 5 },
            { 6, "bags", Fashion, "Bags", "bag", "#A0522D", 6 },
            { 7, "shoes", Fashion, "Shoes", "heel", "#E58FA9", 7 },
            { 8, "wigs", Hair, "Wigs", "wig", "#2B1A12", 8 },
            { 9, "extensions", Hair, "Bundles", "bundle", "#7A4A2A", 9 },
            { 10, "haircare", Hair, "Hair care", "serum", "#C9A15A", 10 },
            { 11, "makeup", Beauty, "Makeup", "lipstick", "#B0203A", 11 },
            { 12, "skincare", Beauty, "Skincare", "jar", "#E8C9B0", 12 },
            { 13, "perfume", Fragrance, "Perfume", "perfume", "#D9A441", 13 },
            { 14, "body-mists", Fragrance, "Body mists", "serum", "#E9A6B4", 14 },
        };

        private static Guid CategoryId(int suffix) => new($"0193b5a0-0001-7000-8000-{suffix:D12}");

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            for (var i = 0; i < Departments.GetLength(0); i++)
            {
                migrationBuilder.InsertData(
                    schema: "oreel_catalog",
                    table: "departments",
                    columns: ["id", "slug", "label", "tagline", "silhouette", "tone", "labels_color", "labels_size", "labels_details", "returns_window_days", "returns_note", "sort_order", "created_at"],
                    values: [Departments[i, 0], Departments[i, 1], Departments[i, 2], Departments[i, 3], Departments[i, 4], Departments[i, 5], Departments[i, 6], Departments[i, 7], Departments[i, 8], Departments[i, 9], Departments[i, 10], Departments[i, 11], SeededAt]);
            }

            for (var i = 0; i < Categories.GetLength(0); i++)
            {
                migrationBuilder.InsertData(
                    schema: "oreel_catalog",
                    table: "categories",
                    columns: ["id", "slug", "department_id", "label", "silhouette", "tone", "sort_order", "created_at"],
                    values: [CategoryId((int)Categories[i, 0]), Categories[i, 1], Categories[i, 2], Categories[i, 3], Categories[i, 4], Categories[i, 5], Categories[i, 6], SeededAt]);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            for (var i = 0; i < Categories.GetLength(0); i++)
            {
                migrationBuilder.DeleteData(schema: "oreel_catalog", table: "categories", keyColumn: "id", keyValue: CategoryId((int)Categories[i, 0]));
            }

            for (var i = 0; i < Departments.GetLength(0); i++)
            {
                migrationBuilder.DeleteData(schema: "oreel_catalog", table: "departments", keyColumn: "id", keyValue: Departments[i, 0]);
            }
        }
    }
}
