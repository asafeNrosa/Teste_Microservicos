using System.ComponentModel.DataAnnotations;
using NotasApi.Models;

namespace NotasApi.DTOs;

public class NotaDto
{
    public int Id { get; set; }
    public int NumSequencial { get; set; }
    public StatusNota Status { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime? DataFechamento { get; set; }
    public List<ItemNotaDto> Itens { get; set; } = new();
}

public class ItemNotaDto
{
    public int Id { get; set; }
    public int ProdutoId { get; set; }
    public string ProdutoCodigo { get; set; } = string.Empty;
    public string ProdutoDescricao { get; set; } = string.Empty;
    public int Quantidade { get; set; }
}

public class AdicionarItemDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Informe um produto válido.")]
    public int ProdutoId { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "A quantidade deve ser maior que zero.")]
    public int Quantidade { get; set; }
}

/// <summary>Produto como a ProdutosApi devolve.</summary>
public class ProdutoExternoDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public int Saldo { get; set; }
}
