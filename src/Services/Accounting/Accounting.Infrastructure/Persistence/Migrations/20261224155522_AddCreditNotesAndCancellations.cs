using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Accounting.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCreditNotesAndCancellations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The counter table becomes one row per series and year. It is renamed, not recreated, so the
            // invoice counters that exist are kept and invoice numbers carry on without gaps or repeats.
            migrationBuilder.DropPrimaryKey(
                name: "pk_invoice_number_counters",
                schema: "accounting",
                table: "invoice_number_counters");

            migrationBuilder.RenameTable(
                name: "invoice_number_counters",
                schema: "accounting",
                newName: "document_number_counters",
                newSchema: "accounting");

            // Every existing row is an invoice counter. The default only fills them and is removed again.
            migrationBuilder.AddColumn<string>(
                name: "series",
                schema: "accounting",
                table: "document_number_counters",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "INV");

            migrationBuilder.Sql("ALTER TABLE accounting.document_number_counters ALTER COLUMN series DROP DEFAULT;");

            migrationBuilder.AddPrimaryKey(
                name: "pk_document_number_counters",
                schema: "accounting",
                table: "document_number_counters",
                columns: new[] { "series", "year" });

            migrationBuilder.AddColumn<DateTime>(
                name: "cancelled_on_utc",
                schema: "accounting",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "credit_notes",
                schema: "accounting",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    credit_note_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invoice_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    issued_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    discount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    subtotal_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_notes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "order_cancellations",
                schema: "accounting",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    credit_note_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cancelled_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_cancellations", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_credit_note_number",
                schema: "accounting",
                table: "credit_notes",
                column: "credit_note_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_customer_id",
                schema: "accounting",
                table: "credit_notes",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_invoice_id",
                schema: "accounting",
                table: "credit_notes",
                column: "invoice_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_order_id",
                schema: "accounting",
                table: "credit_notes",
                column: "order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_order_cancellations_order_id",
                schema: "accounting",
                table: "order_cancellations",
                column: "order_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "credit_notes",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "order_cancellations",
                schema: "accounting");

            migrationBuilder.DropColumn(
                name: "cancelled_on_utc",
                schema: "accounting",
                table: "invoices");

            // Credit note counters have no place in the old table; invoice counters are kept.
            migrationBuilder.Sql("DELETE FROM accounting.document_number_counters WHERE series <> 'INV';");

            migrationBuilder.DropPrimaryKey(
                name: "pk_document_number_counters",
                schema: "accounting",
                table: "document_number_counters");

            migrationBuilder.DropColumn(
                name: "series",
                schema: "accounting",
                table: "document_number_counters");

            migrationBuilder.RenameTable(
                name: "document_number_counters",
                schema: "accounting",
                newName: "invoice_number_counters",
                newSchema: "accounting");

            migrationBuilder.AddPrimaryKey(
                name: "pk_invoice_number_counters",
                schema: "accounting",
                table: "invoice_number_counters",
                column: "year");
        }
    }
}
