using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderProcessing.Persistence.Migrations;

public partial class AddPaymentIdempotency : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "idempotency_key",
            table: "payments",
            type: "character varying(128)",
            maxLength: 128,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "gateway_transaction_id",
            table: "payments",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_payments_idempotency_key",
            table: "payments",
            column: "idempotency_key",
            unique: true,
            filter: "idempotency_key IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_payments_idempotency_key", table: "payments");
        migrationBuilder.DropColumn(name: "gateway_transaction_id", table: "payments");
        migrationBuilder.DropColumn(name: "idempotency_key", table: "payments");
    }
}
