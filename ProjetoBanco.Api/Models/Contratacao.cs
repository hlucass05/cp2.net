namespace ProjetoBanco.Api.Models;

public enum StatusContratacao
{
    PENDENTE = 0,
    APROVADA = 1,
    RECUSADA = 2
}

public class Contratacao
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    // Produto escolhido: Emprestimo
    public decimal ValorSolicitado { get; set; }
    public int PrazoMeses { get; set; }
    public decimal RendaMensal { get; set; }

    // Resultado do processamento
    public StatusContratacao Status { get; set; } = StatusContratacao.PENDENTE;
    public decimal? ScoreCalculado { get; set; }
    public decimal? TaxaJurosAplicada { get; set; }
    public string? MotivoRecusa { get; set; }

    public DateTime DataSolicitacao { get; set; } = DateTime.UtcNow;
    public DateTime? DataProcessamento { get; set; }
}