using ImpressaoApi.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ImpressaoApi.Pdf;

/// <summary>Monta o PDF da nota a partir dos dados (snapshot) que a própria nota guarda.</summary>
public static class NotaPdf
{
    private static readonly TimeZoneInfo Fuso = ObterFuso();

    public static byte[] Gerar(NotaDto nota, DateTime impressoEmUtc)
    {
        var totalItens = nota.Itens.Sum(i => i.Quantidade);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Column(col =>
                {
                    col.Item().Text($"Nota Fiscal nº {nota.NumSequencial}").FontSize(20).Bold();
                    col.Item().Text($"Status: {nota.Status}");
                    col.Item().Text($"Emitida em: {Formatar(nota.DataCriacao)}");
                    if (nota.DataFechamento is not null)
                        col.Item().Text($"Fechada em: {Formatar(nota.DataFechamento.Value)}");
                });

                page.Content().PaddingVertical(15).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(colunas =>
                        {
                            colunas.RelativeColumn(2);
                            colunas.RelativeColumn(5);
                            colunas.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().BorderBottom(1).PaddingVertical(4).Text("Código").Bold();
                            header.Cell().BorderBottom(1).PaddingVertical(4).Text("Descrição").Bold();
                            header.Cell().BorderBottom(1).PaddingVertical(4).AlignRight().Text("Quantidade").Bold();
                        });

                        foreach (var item in nota.Itens)
                        {
                            table.Cell().PaddingVertical(3).Text(item.ProdutoCodigo);
                            table.Cell().PaddingVertical(3).Text(item.ProdutoDescricao);
                            table.Cell().PaddingVertical(3).AlignRight().Text(item.Quantidade.ToString());
                        }
                    });

                    col.Item().PaddingTop(10).AlignRight().Text($"Total de unidades: {totalItens}").Bold();
                });

                page.Footer().AlignCenter().Text($"Impresso em {Formatar(impressoEmUtc)}").FontSize(9);
            });
        }).GeneratePdf();
    }

    private static string Formatar(DateTime utc)
    {
        var data = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(data, Fuso).ToString("dd/MM/yyyy HH:mm");
    }

    private static TimeZoneInfo ObterFuso()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
    }
}
