namespace MinhasFinancas.Domain.Entities;

public class ParcelaDivida
{
    public Guid Id { get; private set; }
    public Guid DividaId { get; private set; }
    public int Numero { get; private set; }
    public decimal Valor { get; private set; }
    public DateOnly DataVencimento { get; private set; }
    public bool Paga { get; private set; }
    public DateOnly? DataPagamento { get; private set; }

    // EF Core
    private ParcelaDivida() { }

    public static ParcelaDivida Criar(Guid dividaId, int numero, decimal valor, DateOnly dataVencimento)
    {
        if (valor <= 0)
            throw new ArgumentException("Valor da parcela deve ser maior que zero.");

        if (numero < 1)
            throw new ArgumentException("Número da parcela deve ser maior que zero.");

        return new ParcelaDivida
        {
            Id = Guid.NewGuid(),
            DividaId = dividaId,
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

    /// <summary>Reconstrói uma parcela de dívida a partir de um backup, preservando Id e status original.</summary>
    public static ParcelaDivida Reconstruir(Guid id, Guid dividaId, int numero, decimal valor, DateOnly dataVencimento, bool paga, DateOnly? dataPagamento) =>
        new()
        {
            Id = id,
            DividaId = dividaId,
            Numero = numero,
            Valor = valor,
            DataVencimento = dataVencimento,
            Paga = paga,
            DataPagamento = dataPagamento
        };
}
