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

            // Ajuste manual: se já existem notas, a sequência começa depois do maior número atual,
            // senão a próxima nota repetiria um número e violaria o índice único.
            migrationBuilder.Sql(@"
DECLARE @proximo int = (SELECT ISNULL(MAX(NumSequencial), 0) + 1 FROM NotasFiscais);
DECLARE @sql nvarchar(200) = N'ALTER SEQUENCE SeqNumeroNota RESTART WITH ' + CAST(@proximo AS nvarchar(20));
EXEC sp_executesql @sql;");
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

            // Ajuste manual: a sequência só pode ser removida depois do default que a usa.
            migrationBuilder.DropSequence(
                name: "SeqNumeroNota");
        }
    }
}
