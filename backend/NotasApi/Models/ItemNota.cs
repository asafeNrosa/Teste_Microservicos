namespace NotasApi.Models;

/// <summary>
/// Item de uma nota. Guarda o ProdutoId (elo lógico com a ProdutosApi) e uma
/// cópia (snapshot) do código e da descrição no momento da venda: a nota é um
/// documento histórico e não muda se o produto for editado ou excluído depois.
/// </summary>
public class ItemNota
{
    public int Id { get; set; }
    public int NotaId { get; set; }
    public int ProdutoId { get; set; }
    public string ProdutoCodigo { get; set; } = string.Empty;
    public string ProdutoDescricao { get; set; } = string.Empty;
    public int Quantidade { get; set; }

    public NotaFiscal Nota { get; set; } = null!;
}
