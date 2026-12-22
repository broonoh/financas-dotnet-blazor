using MediatR;
using MinhasFinancas.Domain.Interfaces;

namespace MinhasFinancas.Application.Commands.Auth;

public class AlterarSenhaCommandHandler : IRequestHandler<AlterarSenhaCommand>
{
    private readonly IUsuarioRepository _repo;
    private readonly ISenhaService _senhaService;
    private readonly IUnitOfWork _uow;

    public AlterarSenhaCommandHandler(IUsuarioRepository repo, ISenhaService senhaService, IUnitOfWork uow)
    {
        _repo = repo;
        _senhaService = senhaService;
        _uow = uow;
    }

    public async Task Handle(AlterarSenhaCommand request, CancellationToken ct)
    {
        var u = await _repo.ObterPorIdAsync(request.UsuarioId, ct)
            ?? throw new KeyNotFoundException("Usuário não encontrado.");

        if (!_senhaService.VerificarSenha(request.SenhaAtual, u.SenhaHash.Valor))
            throw new ArgumentException("Senha atual incorreta.");

        if (!_senhaService.SenhaForte(request.NovaSenha))
            throw new ArgumentException("A nova senha deve ter pelo menos 12 caracteres, com maiúscula, minúscula, número e caractere especial.");

        u.DefinirSenha(_senhaService.HashSenha(request.NovaSenha));
        _repo.Atualizar(u);
        await _uow.CommitAsync(ct);
    }
}
