using MediatR;
using MinhasFinancas.Application.DTOs;

namespace MinhasFinancas.Application.Queries;

public record ObterBackupQuery(Guid UsuarioId) : IRequest<BackupDto>;
