namespace ProjetoBanco.Api.Dtos;

public record CriarContratacaoDto(
    int ClienteId,
    decimal ValorSolicitado,
    int PrazoMeses,
    decimal RendaMensal
);

public record ContratacaoResponseDto(
    int Id,
    int ClienteId,
    decimal ValorSolicitado,
    int PrazoMeses,
    decimal RendaMensal,
    string Status,
    decimal? ScoreCalculado,
    decimal? TaxaJurosAplicada,
    string? MotivoRecusa,
    DateTime DataSolicitacao,
    DateTime? DataProcessamento
);