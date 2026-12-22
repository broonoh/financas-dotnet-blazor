using MediatR;

namespace MinhasFinancas.Application.Commands.Auth;

public record RedefinirSenhaCommand(string Email, DateOnly? DataNascimento, string NovaSenha) : IRequest;
