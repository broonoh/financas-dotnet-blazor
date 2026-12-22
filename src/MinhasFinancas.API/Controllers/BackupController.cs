using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Application.Commands.Backup;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Application.Queries;
using System.Security.Claims;

namespace MinhasFinancas.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BackupController : ControllerBase
{
    private readonly IMediator _mediator;

    public BackupController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [ProducesResponseType(typeof(BackupDto), 200)]
    public async Task<IActionResult> Exportar(CancellationToken ct)
    {
        var usuarioId = ObterUsuarioId();
        if (usuarioId == null) return Unauthorized();

        var backup = await _mediator.Send(new ObterBackupQuery(usuarioId.Value), ct);
        var nomeArquivo = $"minhas-financas-backup-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json";
        return File(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(backup), "application/json", nomeArquivo);
    }

    [HttpPost("restaurar")]
    [ProducesResponseType(typeof(RestaurarBackupResultadoDto), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Restaurar([FromBody] BackupDto backup, CancellationToken ct)
    {
        var usuarioId = ObterUsuarioId();
        if (usuarioId == null) return Unauthorized();

        try
        {
            var resultado = await _mediator.Send(new RestaurarBackupCommand(usuarioId.Value, backup), ct);
            return Ok(resultado);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            return BadRequest(new { message = "Arquivo de backup inválido." });
        }
    }

    private Guid? ObterUsuarioId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}
