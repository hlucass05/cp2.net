namespace ProjetoBanco.Api.Dtos;

public record CriarAgenciaDto(
    string Codigo,
    string Nome,
    string Endereco
);

public record AgenciaResponseDto(
    int Id,
    string Codigo,
    string Nome,
    string Endereco
);