using System.ComponentModel.DataAnnotations;

namespace ProdutosApi.DTOs;

/// <summary>Resposta da API. Nunca é usado como entrada.</summary>
public class ProdutoDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public int Saldo { get; set; }
    public DateTime DataCriacao { get; set; }
}

/// <summary>
/// Entrada para criar e atualizar. Não tem Id nem DataCriacao:
/// o cliente não decide campos que pertencem ao servidor (evita overposting).
/// </summary>
public class ProdutoInputDto
{
    [Required(ErrorMessage = "Informe o código.")]
    [StringLength(50, ErrorMessage = "O código deve ter até 50 caracteres.")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a descrição.")]
    [StringLength(200, ErrorMessage = "A descrição deve ter até 200 caracteres.")]
    public string Descricao { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "O saldo não pode ser negativo.")]
    public int Saldo { get; set; }
}

public class MovimentoSaldoDto
{
    [Range(1, int.MaxValue, ErrorMessage = "A quantidade deve ser maior que zero.")]
    public int Quantidade { get; set; }
}

public record SaldoDto(int Id, int Saldo);
