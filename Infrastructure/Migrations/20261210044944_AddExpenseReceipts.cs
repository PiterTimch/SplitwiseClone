using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SplitwiseClone.Infrastructure.Migrations
{
    public partial class AddExpenseReceipts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "ReceiptKey", table: "Expense", type: "character varying(300)", maxLength: 300, nullable: true);
            migrationBuilder.AddColumn<string>(name: "ReceiptContentType", table: "Expense", type: "character varying(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "ReceiptFileName", table: "Expense", type: "character varying(255)", maxLength: 255, nullable: true);
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ReceiptKey", table: "Expense");
            migrationBuilder.DropColumn(name: "ReceiptContentType", table: "Expense");
            migrationBuilder.DropColumn(name: "ReceiptFileName", table: "Expense");
        }
    }
}
