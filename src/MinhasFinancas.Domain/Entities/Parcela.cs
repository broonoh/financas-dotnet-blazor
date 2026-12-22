namespace MinhasFinancas.Domain.Entities;

public class Parcela
{
    public Guid Id { get; private set; }
    public Guid DespesaId { get; private set; }
    public int Numero { get; private set; }
    public decimal Valor { get; private set; }
    public DateOnly DataVencimento { get; private set; }
    public bool Paga { get; private set; }
    public DateOnly? DataPagamento { get; private set; }

    // EF Core
    private Parcela() { }

    public static Parcela Criar(Guid despesaId, int numero, decimal valor, DateOnly dataVencimento)
    {
        if (valor <= 0)
            throw new ArgumentException("Valor da parcela deve ser maior que zero.");

        if (numero < 1)
            throw new ArgumentException("Número da parcela deve ser maior que zero.");

        return new Parcela
        {
            Id = Guid.NewGuid(),
            DespesaId = despesaId,
            Numero = numero,
            Valor = valor,
            DataVencimento = dataVencimento,
            Paga = false
        };
    }

    public void MarcarPaga(DateOnly? dataPagamento = null)
    {
        Paga = true;
        DataPagamento = dataPagamento ?? DateOnly.FromDateTime(DateTime.UtcNow);
    }

    public void DesmarcarPaga()
    {
        Paga = false;
        DataPagamento = null;
    }

    public void AtualizarValor(decimal novoValor)
    {
        if (novoValor <= 0)
            throw new ArgumentException("Valor deve ser maior que zero.");
        Valor = novoValor;
    }

    public void AtualizarDataVencimento(DateOnly novaData) => DataVencimento = novaData;

    /// <summary>Reconstrói uma parcela a partir de um backup, preservando Id e status original.</summary>
    public static Parcela Reconstruir(Guid id, Guid despesaId, int numero, decimal valor, DateOnly dataVencimento, bool paga, DateOnly? dataPagamento) =>
        new()
        {
            Id = id,
            DespesaId = despesaId,
            Numero = numero,
            Valor = valor,
            DataVencimento = dataVencimento,
            Paga = paga,
            DataPagamento = dataPagamento
        };
}
