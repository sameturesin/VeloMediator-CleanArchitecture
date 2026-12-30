using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Database.PostgreSql.Migrations.Shop
{
    /// <inheritdoc />
    public partial class VeloMediatorPreview4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "OutboxPositions",
                schema: "shop");

            migrationBuilder.AddColumn<string>(
                name: "GroupId",
                schema: "shop",
                table: "OutboxMessages",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrderingKey",
                schema: "shop",
                table: "OutboxMessages",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Position",
                schema: "shop",
                table: "OutboxMessages",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                schema: "shop",
                table: "OutboxMessages",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AuditEntries",
                schema: "shop",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Command = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    GroupId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DurationMilliseconds = table.Column<double>(type: "double precision", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    TraceId = table.Column<string>(type: "character varying(32)", unicode: false, maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OrderHistory",
                schema: "shop",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    What = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderHistory_Orders_OrderId",
                        column: x => x.OrderId,
                        principalSchema: "shop",
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RecurringCommands",
                schema: "shop",
                columns: table => new
                {
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Schedule = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    PlannedFor = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LeaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SucceededAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FailedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringCommands", x => x.Name);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_OrderingKey_DeliveredAt_Position",
                schema: "shop",
                table: "OutboxMessages",
                columns: new[] { "OrderingKey", "DeliveredAt", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_StartedAt",
                schema: "shop",
                table: "AuditEntries",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_UserId_StartedAt",
                schema: "shop",
                table: "AuditEntries",
                columns: new[] { "UserId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderHistory_OrderId",
                schema: "shop",
                table: "OrderHistory",
                column: "OrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditEntries",
                schema: "shop");

            migrationBuilder.DropTable(
                name: "OrderHistory",
                schema: "shop");

            migrationBuilder.DropTable(
                name: "RecurringCommands",
                schema: "shop");

            migrationBuilder.DropIndex(
                name: "IX_OutboxMessages_OrderingKey_DeliveredAt_Position",
                schema: "shop",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "GroupId",
                schema: "shop",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "OrderingKey",
                schema: "shop",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "Position",
                schema: "shop",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "UserId",
                schema: "shop",
                table: "OutboxMessages");

            migrationBuilder.DropSequence(
                name: "OutboxPositions",
                schema: "shop");
        }
    }
}
