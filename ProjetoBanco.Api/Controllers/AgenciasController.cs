using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoBanco.Api.Data;
using ProjetoBanco.Api.Dtos;
using ProjetoBanco.Api.Models;

namespace ProjetoBanco.Api.Controllers;

[ApiController]
[Route("api/agencias")]
public class AgenciasController : ControllerBase
{
    private readonly AppDbContext _db;

    public AgenciasController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarAgenciaDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Codigo) || string.IsNullOrWhiteSpace(dto.Nome))
        {
            return BadRequest(new { erro = "Codigo e Nome sao obrigatorios" });
        }

        var existente = await _db.Agencias.FirstOrDefaultAsync(a => a.Codigo == dto.Codigo);
        if (existente is not null)
        {
            return Conflict(new { erro = "Ja existe agencia com esse codigo" });
        }

        var agencia = new Agencia
        {
            Codigo = dto.Codigo,
            Nome = dto.Nome,
            Endereco = dto.Endereco
        };

        _db.Agencias.Add(agencia);
        await _db.SaveChangesAsync();

        var response = new AgenciaResponseDto(agencia.Id, agencia.Codigo, agencia.Nome, agencia.Endereco);
        return CreatedAtAction(nameof(Buscar), new { id = agencia.Id }, response);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Buscar(int id)
    {
        var agencia = await _db.Agencias.FindAsync(id);
        if (agencia is null)
        {
            return NotFound(new { erro = "Agencia nao encontrada" });
        }

        var response = new AgenciaResponseDto(agencia.Id, agencia.Codigo, agencia.Nome, agencia.Endereco);
        return Ok(response);
    }
}