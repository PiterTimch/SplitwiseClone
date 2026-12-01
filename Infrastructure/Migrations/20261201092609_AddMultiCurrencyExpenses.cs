using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SplitwiseClone.Infrastructure.Migrations;

public partial class AddMultiCurrencyExpenses : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Currency",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Currency", currency => currency.Code));

        migrationBuilder.Sql("INSERT INTO \"Currency\" (\"Code\", \"Name\") VALUES ('EUR', 'Euro'), ('PLN', 'Polish złoty'), ('UAH', 'Ukrainian hryvnia'), ('USD', 'US dollar');");

        migrationBuilder.AddColumn<string>(name: "CurrencyCode", table: "Group", type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "UAH");
        migrationBuilder.AddColumn<decimal>(name: "OriginalAmount", table: "Expense", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<string>(name: "OriginalCurrencyCode", table: "Expense", type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "UAH");
        migrationBuilder.AddColumn<decimal>(name: "ExchangeRate", table: "Expense", type: "numeric(18,6)", precision: 18, scale: 6, nullable: false, defaultValue: 1m);
        migrationBuilder.AddColumn<string>(name: "GroupCurrencyCode", table: "Expense", type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "UAH");

        migrationBuilder.Sql("UPDATE \"Expense\" SET \"OriginalAmount\" = \"TotalCost\", \"GroupCurrencyCode\" = COALESCE((SELECT \"CurrencyCode\" FROM \"Group\" WHERE \"Group\".\"Id\" = \"Expense\".\"GroupId\"), 'UAH');");

        migrationBuilder.AlterColumn<string>(name: "CurrencyCode", table: "Group", type: "character varying(3)", maxLength: 3, nullable: false, oldClrType: typeof(string), oldType: "character varying(3)", oldMaxLength: 3, oldDefaultValue: "UAH");
        migrationBuilder.AlterColumn<decimal>(name: "OriginalAmount", table: "Expense", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, oldClrType: typeof(decimal), oldType: "numeric(18,2)", oldPrecision: 18, oldScale: 2, oldDefaultValue: 0m);
        migrationBuilder.AlterColumn<string>(name: "OriginalCurrencyCode", table: "Expense", type: "character varying(3)", maxLength: 3, nullable: false, oldClrType: typeof(string), oldType: "character varying(3)", oldMaxLength: 3, oldDefaultValue: "UAH");
        migrationBuilder.AlterColumn<decimal>(name: "ExchangeRate", table: "Expense", type: "numeric(18,6)", precision: 18, scale: 6, nullable: false, oldClrType: typeof(decimal), oldType: "numeric(18,6)", oldPrecision: 18, oldScale: 6, oldDefaultValue: 1m);
        migrationBuilder.AlterColumn<string>(name: "GroupCurrencyCode", table: "Expense", type: "character varying(3)", maxLength: 3, nullable: false, oldClrType: typeof(string), oldType: "character varying(3)", oldMaxLength: 3, oldDefaultValue: "UAH");

        migrationBuilder.CreateIndex(name: "IX_Group_CurrencyCode", table: "Group", column: "CurrencyCode");
        migrationBuilder.CreateIndex(name: "IX_Expense_GroupCurrencyCode", table: "Expense", column: "GroupCurrencyCode");
        migrationBuilder.CreateIndex(name: "IX_Expense_OriginalCurrencyCode", table: "Expense", column: "OriginalCurrencyCode");
        migrationBuilder.AddForeignKey(name: "FK_Group_Currency_CurrencyCode", table: "Group", column: "CurrencyCode", principalTable: "Currency", principalColumn: "Code", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Expense_Currency_GroupCurrencyCode", table: "Expense", column: "GroupCurrencyCode", principalTable: "Currency", principalColumn: "Code", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Expense_Currency_OriginalCurrencyCode", table: "Expense", column: "OriginalCurrencyCode", principalTable: "Currency", principalColumn: "Code", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_Expense_Currency_GroupCurrencyCode", table: "Expense");
        migrationBuilder.DropForeignKey(name: "FK_Expense_Currency_OriginalCurrencyCode", table: "Expense");
        migrationBuilder.DropForeignKey(name: "FK_Group_Currency_CurrencyCode", table: "Group");
        migrationBuilder.DropIndex(name: "IX_Group_CurrencyCode", table: "Group");
        migrationBuilder.DropIndex(name: "IX_Expense_GroupCurrencyCode", table: "Expense");
        migrationBuilder.DropIndex(name: "IX_Expense_OriginalCurrencyCode", table: "Expense");
        migrationBuilder.DropColumn(name: "CurrencyCode", table: "Group");
        migrationBuilder.DropColumn(name: "OriginalAmount", table: "Expense");
        migrationBuilder.DropColumn(name: "OriginalCurrencyCode", table: "Expense");
        migrationBuilder.DropColumn(name: "ExchangeRate", table: "Expense");
        migrationBuilder.DropColumn(name: "GroupCurrencyCode", table: "Expense");
        migrationBuilder.DropTable(name: "Currency");
    }
}
