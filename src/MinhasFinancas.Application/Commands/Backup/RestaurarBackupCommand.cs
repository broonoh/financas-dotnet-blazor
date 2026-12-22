using MediatR;
using MinhasFinancas.Application.DTOs;

namespace MinhasFinancas.Application.Commands.Backup;

/// <summary>Substitui todos os dados do usuário pelos contidos no backup.</summary>
public record RestaurarBackupCommand(Guid UsuarioId, BackupDto Backup) : IRequest<RestaurarBackupResultadoDto>;
