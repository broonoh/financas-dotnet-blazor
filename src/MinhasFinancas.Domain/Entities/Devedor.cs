namespace MinhasFinancas.Domain.Entities;

public class Devedor
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public DateTime DataCriacao { get; private set; }

    // EF Core
    private Devedor() { }

    public static Devedor Criar(Guid usuarioId, string nome)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Length < 2 || nome.Length > 100)
            throw new ArgumentException("Nome do devedor deve ter entre 2 e 100 caracteres.");

        return new Devedor
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            DataCriacao = DateTime.UtcNow
        };
    }

    public void Atualizar(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Length < 2 || nome.Length > 100)
            throw new ArgumentException("Nome do devedor deve ter entre 2 e 100 caracteres.");

        Nome = nome.Trim();
    }

    /// <summary>Reconstrói um devedor a partir de um backup, preservando Id e data original.</summary>
    public static Devedor Reconstruir(Guid id, Guid usuarioId, string nome, DateTime dataCriacao) =>
        new() { Id = id, UsuarioId = usuarioId, Nome = nome, DataCriacao = dataCriacao };
}
