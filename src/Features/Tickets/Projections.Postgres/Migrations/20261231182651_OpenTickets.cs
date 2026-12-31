using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Helpdesk.Tickets.Projections.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class OpenTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tickets");

            migrationBuilder.CreateTable(
                name: "open_tickets",
                schema: "tickets",
                columns: table => new
                {
                    ticket_id = table.Column<string>(type: "text", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    priority = table.Column<string>(type: "text", nullable: false),
                    assigned_to = table.Column<string>(type: "text", nullable: true),
                    opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_open_tickets", x => x.ticket_id);
                });

            migrationBuilder.CreateTable(
                name: "projection_checkpoints",
                schema: "tickets",
                columns: table => new
                {
                    key = table.Column<string>(type: "text", nullable: false),
                    position = table.Column<decimal>(type: "numeric(20,0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_projection_checkpoints", x => x.key);
                });

            migrationBuilder.CreateIndex(
                name: "ix_open_tickets_opened_at_ticket_id",
                schema: "tickets",
                table: "open_tickets",
                columns: new[] { "opened_at", "ticket_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "open_tickets",
                schema: "tickets");

            migrationBuilder.DropTable(
                name: "projection_checkpoints",
                schema: "tickets");
        }
    }
}
