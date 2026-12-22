using MediatR;

namespace MinhasFinancas.Application.Commands.Auth;

public record AlterarSenhaCommand(Guid UsuarioId, string SenhaAtual, string NovaSenha) : IRequest;
