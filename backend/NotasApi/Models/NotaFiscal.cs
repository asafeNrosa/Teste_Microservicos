namespace NotasApi.Models;

public enum StatusNota
{
    Aberta,
    Fechada
}

public class NotaFiscal
{
    public int Id { get; set; }

    /// <summary>Número gerado pela SEQUENCE do SQL Server (sem corrida entre requisições).</summary>
    public int NumSequencial { get; set; }

    public StatusNota Status { get; set; } = StatusNota.Aberta;
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
    public DateTime? DataFechamento { get; set; }

    public List<ItemNota> Itens { get; set; } = new();
}
