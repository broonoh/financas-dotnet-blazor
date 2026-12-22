using MediatR;
using MinhasFinancas.Domain.Interfaces;

namespace MinhasFinancas.Application.Commands.Auth;

public class RedefinirSenhaCommandHandler : IRequestHandler<RedefinirSenhaCommand>
{
    private readonly IUsuarioRepository _repo;
    private readonly ISenhaService _senhaService;
    private readonly IUnitOfWork _uow;

    public RedefinirSenhaCommandHandler(IUsuarioRepository repo, ISenhaService senhaService, IUnitOfWork uow)
    {
        _repo = repo;
        _senhaService = senhaService;
        _uow = uow;
    }

    public async Task Handle(RedefinirSenhaCommand request, CancellationToken ct)
    {
        var u = await _repo.ObterPorEmailAsync(request.Email, ct);

        // Mensagem genérica para não revelar se o e-mail existe ou se a data bateu.
        const string erroIdentidade = "Não foi possível redefinir a senha. Verifique o e-mail e a data de nascimento informados.";

        if (u is null)
            throw new ArgumentException(erroIdentidade);

        if (request.DataNascimento is DateOnly data && data != u.DataNascimento)
            throw new ArgumentException(erroIdentidade);

        if (!_senhaService.SenhaForte(request.NovaSenha))
            throw new ArgumentException("A nova senha deve ter pelo menos 12 caracteres, com maiúscula, minúscula, número e caractere especial.");

        u.DefinirSenha(_senhaService.HashSenha(request.NovaSenha));
        _repo.Atualizar(u);
        await _uow.CommitAsync(ct);
    }
}
