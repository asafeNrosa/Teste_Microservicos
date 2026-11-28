using ProdutosApi.DTOs;
using ProdutosApi.Models;

namespace ProdutosApi.Mappings;

/// <summary>
/// Mapeamento explícito entre entidade e DTOs. Campo novo sem mapeamento
/// vira erro de compilação ou fica visível aqui, em vez de sumir em silêncio.
/// </summary>
public static class ProdutoMapeamento
{
    public static ProdutoDto ParaDto(this Produto produto) => new()
    {
        Id = produto.Id,
        Codigo = produto.Codigo,
        Descricao = produto.Descricao,
        Saldo = produto.Saldo,
        DataCriacao = produto.DataCriacao
    };

    public static Produto ParaEntidade(this ProdutoInputDto dto) => new()
    {
        Codigo = dto.Codigo,
        Descricao = dto.Descricao,
        Saldo = dto.Saldo
    };

    /// <summary>Atualiza só os campos que o cliente pode alterar (Id, Ativo e DataCriacao ficam intactos).</summary>
    public static void AplicarEm(this ProdutoInputDto dto, Produto produto)
    {
        produto.Codigo = dto.Codigo;
        produto.Descricao = dto.Descricao;
        produto.Saldo = dto.Saldo;
    }
}
