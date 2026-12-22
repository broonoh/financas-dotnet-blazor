namespace MinhasFinancas.Domain.Entities;

public class CategoriaReceita
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public DateTime DataCriacao { get; private set; }

    // EF Core
    private CategoriaReceita() { }

    public static CategoriaReceita Criar(Guid usuarioId, string nome)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Length < 2 || nome.Length > 50)
            throw new ArgumentException("Nome deve ter entre 2 e 50 caracteres.");

        return new CategoriaReceita
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            DataCriacao = DateTime.UtcNow
        };
    }

    public void Atualizar(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Length < 2 || nome.Length > 50)
            throw new ArgumentException("Nome deve ter entre 2 e 50 caracteres.");

        Nome = nome.Trim();
    }

    /// <summary>Reconstrói uma categoria de receita a partir de um backup, preservando Id e data original.</summary>
    public static CategoriaReceita Reconstruir(Guid id, Guid usuarioId, string nome, DateTime dataCriacao) =>
        new() { Id = id, UsuarioId = usuarioId, Nome = nome, DataCriacao = dataCriacao };
}
