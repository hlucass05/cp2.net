using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoBanco.Api.Data;
using ProjetoBanco.Api.Dtos;
using ProjetoBanco.Api.Models;

namespace ProjetoBanco.Api.Controllers;

[ApiController]
[Route("api/clientes")]
public class ClientesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ClientesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost("pf")]
    public async Task<IActionResult> CriarPf([FromBody] CriarPessoaFisicaDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Cpf) || string.IsNullOrWhiteSpace(dto.Nome))
        {
            return BadRequest(new { erro = "Nome e CPF sao obrigatorios" });
        }

        var agencia = await _db.Agencias.FindAsync(dto.AgenciaId);
        if (agencia is null)
        {
            return NotFound(new { erro = "Agencia nao encontrada" });
        }

        var existente = await _db.PessoasFisicas.FirstOrDefaultAsync(p => p.Cpf == dto.Cpf);
        if (existente is not null)
        {
            return Conflict(new { erro = "Ja existe cliente com esse CPF" });
        }

        var pf = new PessoaFisica
        {
            Nome = dto.Nome,
            Email = dto.Email,
            Cpf = dto.Cpf,
            DataNascimento = dto.DataNascimento,
            AgenciaId = dto.AgenciaId
        };

        _db.PessoasFisicas.Add(pf);
        await _db.SaveChangesAsync();

        var response = MontarResponse(pf);
        return CreatedAtAction(nameof(Buscar), new { id = pf.Id }, response);
    }

    [HttpPost("pj")]
    public async Task<IActionResult> CriarPj([FromBody] CriarPessoaJuridicaDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Cnpj) || string.IsNullOrWhiteSpace(dto.Nome))
        {
            return BadRequest(new { erro = "Nome e CNPJ sao obrigatorios" });
        }

        var agencia = await _db.Agencias.FindAsync(dto.AgenciaId);
        if (agencia is null)
        {
            return NotFound(new { erro = "Agencia nao encontrada" });
        }

        var existente = await _db.PessoasJuridicas.FirstOrDefaultAsync(p => p.Cnpj == dto.Cnpj);
        if (existente is not null)
        {
            return Conflict(new { erro = "Ja existe cliente com esse CNPJ" });
        }

        var pj = new PessoaJuridica
        {
            Nome = dto.Nome,
            Email = dto.Email,
            Cnpj = dto.Cnpj,
            RazaoSocial = dto.RazaoSocial,
            AgenciaId = dto.AgenciaId
        };

        _db.PessoasJuridicas.Add(pj);
        await _db.SaveChangesAsync();

        var response = MontarResponse(pj);
        return CreatedAtAction(nameof(Buscar), new { id = pj.Id }, response);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Buscar(int id)
    {
        var cliente = await _db.Clientes.FindAsync(id);
        if (cliente is null)
        {
            return NotFound(new { erro = "Cliente nao encontrado" });
        }

        return Ok(MontarResponse(cliente));
    }

    private static ClienteResponseDto MontarResponse(Cliente cliente)
    {
        return cliente switch
        {
            PessoaFisica pf => new ClienteResponseDto(
                pf.Id, "PF", pf.Nome, pf.Email, pf.AgenciaId,
                pf.Cpf, pf.DataNascimento, null, null
            ),
            PessoaJuridica pj => new ClienteResponseDto(
                pj.Id, "PJ", pj.Nome, pj.Email, pj.AgenciaId,
                null, null, pj.Cnpj, pj.RazaoSocial
            ),
            _ => new ClienteResponseDto(
                cliente.Id, "?", cliente.Nome, cliente.Email, cliente.AgenciaId,
                null, null, null, null
            )
        };
    }
}