namespace Oficina.Billing.Domain.Entities;

/// <summary>
/// Snapshot dos itens recebidos no evento OrcamentoSolicitado.
/// Persistidos junto do Orçamento como cópia (não consulta ao OS Service).
/// </summary>
public class ItemOrcamentoSnapshot
{
    public Guid Id { get; private set; }
    public Guid OrcamentoId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public Guid ItemId { get; private set; }
    public string Descricao { get; private set; } = string.Empty;
    public int Quantidade { get; private set; }
    public decimal PrecoUnitario { get; private set; }

    public decimal SubTotal => Quantidade * PrecoUnitario;

    protected ItemOrcamentoSnapshot() { }

    public ItemOrcamentoSnapshot(Guid orcamentoId, string tipo, Guid itemId, string descricao, int quantidade, decimal precoUnitario)
    {
        Id = Guid.NewGuid();
        OrcamentoId = orcamentoId;
        Tipo = tipo;
        ItemId = itemId;
        Descricao = descricao;
        Quantidade = quantidade;
        PrecoUnitario = precoUnitario;
    }
}
