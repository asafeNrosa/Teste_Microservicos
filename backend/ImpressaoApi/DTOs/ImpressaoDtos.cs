namespace ImpressaoApi.DTOs;

/// <summary>Espelha o modelo ImpressaoLog campo a campo.</summary>
public class ImpressaoLogDto
{
    public int Id { get; set; }
    public int NotaId { get; set; }
    public DateTime DataImpressao { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? MensagemErro { get; set; }
}

/// <summary>Nota como a NotasApi devolve (status em texto).</summary>
public class NotaDto
{
    public int Id { get; set; }
    public int NumSequencial { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime DataCriacao { get; set; }
    public DateTime? DataFechamento { get; set; }
    public List<ItemNotaDto> Itens { get; set; } = new();
}

public class ItemNotaDto
{
    public int ProdutoId { get; set; }
    public string ProdutoCodigo { get; set; } = string.Empty;
    public string ProdutoDescricao { get; set; } = string.Empty;
    public int Quantidade { get; set; }
}
