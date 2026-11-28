using NotasApi.DTOs;
using NotasApi.Models;

namespace NotasApi.Mappings;

/// <summary>Mapeamento explícito: o ProdutoId do item sai da entidade, nunca de um valor padrão silencioso.</summary>
public static class NotaMapeamento
{
    public static NotaDto ParaDto(this NotaFiscal nota) => new()
    {
        Id = nota.Id,
        NumSequencial = nota.NumSequencial,
        Status = nota.Status,
        DataCriacao = nota.DataCriacao,
        DataFechamento = nota.DataFechamento,
        Itens = nota.Itens.OrderBy(i => i.Id).Select(i => i.ParaDto()).ToList()
    };

    public static ItemNotaDto ParaDto(this ItemNota item) => new()
    {
        Id = item.Id,
        ProdutoId = item.ProdutoId,
        ProdutoCodigo = item.ProdutoCodigo,
        ProdutoDescricao = item.ProdutoDescricao,
        Quantidade = item.Quantidade
    };
}
