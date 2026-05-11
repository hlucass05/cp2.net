using Microsoft.AspNetCore.Mvc;
using ProjetoBanco.Api.Data;
using ProjetoBanco.Api.Dtos;
using ProjetoBanco.Api.Messaging;
using ProjetoBanco.Api.Models;

namespace ProjetoBanco.Api.Controllers;

[ApiController]
[Route("api/contratacoes")]
public class ContratacoesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IRabbitMqPublisher _publisher;

    public ContratacoesController(AppDbContext db, IRabbitMqPublisher publisher)
    {
        _db = db;
        _publisher = publisher;
    }

    [HttpPost]
    public async Task<IActionResult> Solicitar([FromBody] CriarContratacaoDto dto)
    {
        if (dto.ValorSolicitado <= 0 || dto.PrazoMeses <= 0 || dto.RendaMensal <= 0)
        {
            return BadRequest(new { erro = "Valores devem ser maiores que zero" });
        }

        var cliente = await _db.Clientes.FindAsync(dto.ClienteId);
        if (cliente is null)
        {
            return NotFound(new { erro = "Cliente nao encontrado" });
        }

        var contratacao = new Contratacao
        {
            ClienteId = dto.ClienteId,
            ValorSolicitado = dto.ValorSolicitado,
            PrazoMeses = dto.PrazoMeses,
            RendaMensal = dto.RendaMensal,
            Status = StatusContratacao.PENDENTE,
            DataSolicitacao = DateTime.UtcNow
        };

        _db.Contratacoes.Add(contratacao);
        await _db.SaveChangesAsync();

        var mensagem = new ContratacaoMensagem(
            contratacao.Id,
            contratacao.ClienteId,
            contratacao.ValorSolicitado,
            contratacao.PrazoMeses,
            contratacao.RendaMensal
        );

        _publisher.Publicar(mensagem);

        var response = MontarResponse(contratacao);
        return AcceptedAtAction(nameof(Buscar), new { id = contratacao.Id }, response);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Buscar(int id)
    {
        var contratacao = await _db.Contratacoes.FindAsync(id);
        if (contratacao is null)
        {
            return NotFound(new { erro = "Contratacao nao encontrada" });
        }

        return Ok(MontarResponse(contratacao));
    }

    private static ContratacaoResponseDto MontarResponse(Contratacao c)
    {
        return new ContratacaoResponseDto(
            c.Id,
            c.ClienteId,
            c.ValorSolicitado,
            c.PrazoMeses,
            c.RendaMensal,
            c.Status.ToString(),
            c.ScoreCalculado,
            c.TaxaJurosAplicada,
            c.MotivoRecusa,
            c.DataSolicitacao,
            c.DataProcessamento
        );
    }
}