using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oreel.Social.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSocial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "oreel_social");

            migrationBuilder.CreateTable(
                name: "picks",
                schema: "oreel_social",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    mood = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    product_ids = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
                    save_count = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    curator_handle = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    curator_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    curator_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_picks", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "wishlist_items",
                schema: "oreel_social",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wishlist_items", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "pick_saves",
                schema: "oreel_social",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pick_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pick_saves", x => x.id);
                    table.ForeignKey(
                        name: "fk_pick_saves_picks_pick_id",
                        column: x => x.pick_id,
                        principalSchema: "oreel_social",
                        principalTable: "picks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pick_saves_pick_id_user_id",
                schema: "oreel_social",
                table: "pick_saves",
                columns: new[] { "pick_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pick_saves_user_id",
                schema: "oreel_social",
                table: "pick_saves",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_picks_save_count_created_at",
                schema: "oreel_social",
                table: "picks",
                columns: new[] { "save_count", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_picks_slug",
                schema: "oreel_social",
                table: "picks",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wishlist_items_user_id_product_id",
                schema: "oreel_social",
                table: "wishlist_items",
                columns: new[] { "user_id", "product_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pick_saves",
                schema: "oreel_social");

            migrationBuilder.DropTable(
                name: "wishlist_items",
                schema: "oreel_social");

            migrationBuilder.DropTable(
                name: "picks",
                schema: "oreel_social");
        }
    }
}
