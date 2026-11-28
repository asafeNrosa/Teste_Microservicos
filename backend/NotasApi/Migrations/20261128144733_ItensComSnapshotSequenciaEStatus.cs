using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NotasApi.Migrations
{
    /// <inheritdoc />
    public partial class ItensComSnapshotSequenciaEStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence<int>(
                name: "SeqNumeroNota");

            migrationBuilder.AlterColumn<string>(
                name: "ProdutoCodigo",
                table: "NotasProdutos",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "ProdutoDescricao",
                table: "NotasProdutos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "ProdutoId",
                table: "NotasProdutos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "NotasFiscais",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "NumSequencial",
                table: "NotasFiscais",
                type: "int",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR SeqNumeroNota",
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<DateTime>(
                name: "DataFechamento",
                table: "NotasFiscais",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProdutoDescricao",
                table: "NotasProdutos");

            migrationBuilder.DropColumn(
                name: "ProdutoId",
                table: "NotasProdutos");

            migrationBuilder.DropColumn(
                name: "DataFechamento",
                table: "NotasFiscais");

            migrationBuilder.DropSequence(
                name: "SeqNumeroNota");

            migrationBuilder.AlterColumn<string>(
                name: "ProdutoCodigo",
                table: "NotasProdutos",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "NotasFiscais",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<int>(
                name: "NumSequencial",
                table: "NotasFiscais",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValueSql: "NEXT VALUE FOR SeqNumeroNota");
        }
    }
}
