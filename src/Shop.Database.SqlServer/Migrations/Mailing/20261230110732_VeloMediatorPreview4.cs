using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Database.SqlServer.Migrations.Mailing
{
    /// <inheritdoc />
    public partial class VeloMediatorPreview4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "OutboxPositions",
                schema: "mailing");

            migrationBuilder.AddColumn<string>(
                name: "GroupId",
                schema: "mailing",
                table: "OutboxMessages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrderingKey",
                schema: "mailing",
                table: "OutboxMessages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Position",
                schema: "mailing",
                table: "OutboxMessages",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                schema: "mailing",
                table: "OutboxMessages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_OrderingKey_DeliveredAt_Position",
                schema: "mailing",
                table: "OutboxMessages",
                columns: new[] { "OrderingKey", "DeliveredAt", "Position" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OutboxMessages_OrderingKey_DeliveredAt_Position",
                schema: "mailing",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "GroupId",
                schema: "mailing",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "OrderingKey",
                schema: "mailing",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "Position",
                schema: "mailing",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "UserId",
                schema: "mailing",
                table: "OutboxMessages");

            migrationBuilder.DropSequence(
                name: "OutboxPositions",
                schema: "mailing");
        }
    }
}
