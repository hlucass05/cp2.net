using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProjetoBanco.Api.Data;
using ProjetoBanco.Api.Dtos;
using ProjetoBanco.Api.Messaging;
using Moq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;

namespace ProjetoBanco.Tests;

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureTestServices(services =>
            {
                var publisherMock = new Mock<IRabbitMqPublisher>();
                publisherMock.Setup(p => p.Publicar(It.IsAny<ContratacaoMensagem>()));
                services.AddSingleton(publisherMock.Object);
            });
        });
    }

    private HttpClient CriarClienteHttp()
    {
        var client = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
        return client;
    }

    private static async Task<int> CriarAgenciaAsync(HttpClient client, string codigo = "AG001")
    {
        var dto = new CriarAgenciaDto(codigo, "Agencia Teste", "Rua A, 100");
        var response = await client.PostAsJsonAsync("/api/agencias", dto);
        response.EnsureSuccessStatusCode();
        var agencia = await response.Content.ReadFromJsonAsync<AgenciaResponseDto>();
        return agencia!.Id;
    }

    [Fact]
    public async Task CadastrarPessoaFisica_DeveRetornar201()
    {
        var client = CriarClienteHttp();
        var agenciaId = await CriarAgenciaAsync(client);

        var dto = new CriarPessoaFisicaDto("Joao", "joao@email.com", "11111111111", new DateTime(1990, 1, 1), agenciaId);
        var response = await client.PostAsJsonAsync("/api/clientes/pf", dto);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task CadastrarPessoaFisica_CpfDuplicado_DeveRetornar409()
    {
        var client = CriarClienteHttp();
        var agenciaId = await CriarAgenciaAsync(client);

        var dto = new CriarPessoaFisicaDto("Joao", "joao@email.com", "22222222222", new DateTime(1990, 1, 1), agenciaId);
        await client.PostAsJsonAsync("/api/clientes/pf", dto);
        var response = await client.PostAsJsonAsync("/api/clientes/pf", dto);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CadastrarPessoaJuridica_DeveRetornar201()
    {
        var client = CriarClienteHttp();
        var agenciaId = await CriarAgenciaAsync(client);

        var dto = new CriarPessoaJuridicaDto("Empresa A", "a@email.com", "33333333000111", "Empresa A Ltda", agenciaId);
        var response = await client.PostAsJsonAsync("/api/clientes/pj", dto);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task CadastrarPessoaJuridica_CnpjDuplicado_DeveRetornar409()
    {
        var client = CriarClienteHttp();
        var agenciaId = await CriarAgenciaAsync(client);

        var dto = new CriarPessoaJuridicaDto("Empresa B", "b@email.com", "44444444000111", "Empresa B Ltda", agenciaId);
        await client.PostAsJsonAsync("/api/clientes/pj", dto);
        var response = await client.PostAsJsonAsync("/api/clientes/pj", dto);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CadastrarClienteComAgenciaInexistente_DeveRetornar404()
    {
        var client = CriarClienteHttp();

        var dto = new CriarPessoaFisicaDto("Maria", "maria@email.com", "55555555555", new DateTime(1995, 5, 5), 999);
        var response = await client.PostAsJsonAsync("/api/clientes/pf", dto);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SolicitarContratacao_DeveRetornar202()
    {
        var client = CriarClienteHttp();
        var agenciaId = await CriarAgenciaAsync(client);

        var pfDto = new CriarPessoaFisicaDto("Carlos", "carlos@email.com", "66666666666", new DateTime(1988, 3, 10), agenciaId);
        var pfResp = await client.PostAsJsonAsync("/api/clientes/pf", pfDto);
        var pf = await pfResp.Content.ReadFromJsonAsync<ClienteResponseDto>();

        var contratacaoDto = new CriarContratacaoDto(pf!.Id, 5000m, 12, 4000m);
        var response = await client.PostAsJsonAsync("/api/contratacoes", contratacaoDto);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    }

    [Fact]
    public async Task SolicitarContratacao_ClienteInexistente_DeveRetornar404()
    {
        var client = CriarClienteHttp();

        var dto = new CriarContratacaoDto(999, 5000m, 12, 4000m);
        var response = await client.PostAsJsonAsync("/api/contratacoes", dto);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ConsultarContratacao_AposCriar_DeveRetornarStatusPendente()
    {
        var client = CriarClienteHttp();
        var agenciaId = await CriarAgenciaAsync(client);

        var pfDto = new CriarPessoaFisicaDto("Ana", "ana@email.com", "77777777777", new DateTime(1992, 7, 20), agenciaId);
        var pfResp = await client.PostAsJsonAsync("/api/clientes/pf", pfDto);
        var pf = await pfResp.Content.ReadFromJsonAsync<ClienteResponseDto>();

        var contratacaoDto = new CriarContratacaoDto(pf!.Id, 3000m, 6, 5000m);
        var criacaoResp = await client.PostAsJsonAsync("/api/contratacoes", contratacaoDto);
        var contratacao = await criacaoResp.Content.ReadFromJsonAsync<ContratacaoResponseDto>();

        var consultaResp = await client.GetAsync($"/api/contratacoes/{contratacao!.Id}");
        var consultada = await consultaResp.Content.ReadFromJsonAsync<ContratacaoResponseDto>();

        Assert.Equal(HttpStatusCode.OK, consultaResp.StatusCode);
        Assert.Equal("PENDENTE", consultada!.Status);
    }
}