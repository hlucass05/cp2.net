namespace ProjetoBanco.Api.Dtos;

public record CriarPessoaFisicaDto(
    string Nome,
    string Email,
    string Cpf,
    DateTime DataNascimento,
    int AgenciaId
);

public record CriarPessoaJuridicaDto(
    string Nome,
    string Email,
    string Cnpj,
    string RazaoSocial,
    int AgenciaId
);

public record ClienteResponseDto(
    int Id,
    string Tipo,
    string Nome,
    string Email,
    int AgenciaId,
    string? Cpf,
    DateTime? DataNascimento,
    string? Cnpj,
    string? RazaoSocial
);