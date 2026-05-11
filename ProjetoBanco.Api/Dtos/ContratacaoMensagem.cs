namespace ProjetoBanco.Api.Dtos;

public record ContratacaoMensagem(
    int ContratacaoId,
    int ClienteId,
    decimal ValorSolicitado,
    int PrazoMeses,
    decimal RendaMensal
);