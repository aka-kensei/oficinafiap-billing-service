using Oficina.Billing.Domain.Enums;
using Oficina.Billing.Domain.Exceptions;

namespace Oficina.Billing.Domain.Entities;

public class Orcamento
{
    public Guid Id { get; private set; }
    public Guid CorrelationId { get; private set; }
    public Guid OrdemDeServicoId { get; private set; }
    public Guid ClienteId { get; private set; }
    public string ClienteEmail { get; private set; } = string.Empty;
    public decimal ValorTotal { get; private set; }
    public StatusOrcamento Status { get; private set; }

    public string? MercadoPagoPreferenceId { get; private set; }
    public string? LinkPagamento { get; private set; }
    public string? QrCodeBase64 { get; private set; }
    public DateTime? ValidoAte { get; private set; }

    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public string? MotivoFalha { get; private set; }

    private readonly List<ItemOrcamentoSnapshot> _itens = new();
    public IReadOnlyCollection<ItemOrcamentoSnapshot> Itens => _itens.AsReadOnly();

    protected Orcamento() { }

    public Orcamento(Guid correlationId, Guid ordemDeServicoId, Guid clienteId, string clienteEmail, decimal valorTotal)
    {
        if (valorTotal <= 0)
            throw new DomainException("Valor do orçamento deve ser positivo.");

        Id = Guid.NewGuid();
        CorrelationId = correlationId;
        OrdemDeServicoId = ordemDeServicoId;
        ClienteId = clienteId;
        ClienteEmail = clienteEmail;
        ValorTotal = valorTotal;
        Status = StatusOrcamento.Pendente;
        CriadoEm = DateTime.UtcNow;
        AtualizadoEm = DateTime.UtcNow;
    }

    public void AdicionarItem(string tipo, Guid itemId, string descricao, int quantidade, decimal precoUnitario)
    {
        _itens.Add(new ItemOrcamentoSnapshot(Id, tipo, itemId, descricao, quantidade, precoUnitario));
    }

    public void MarcarGerado(string preferenceId, string linkPagamento, string? qrCodeBase64, DateTime validoAte)
    {
        if (Status != StatusOrcamento.Pendente)
            throw new DomainException($"Orçamento {Id} não está pendente — não pode ser marcado como gerado.");

        MercadoPagoPreferenceId = preferenceId;
        LinkPagamento = linkPagamento;
        QrCodeBase64 = qrCodeBase64;
        ValidoAte = validoAte;
        Status = StatusOrcamento.Gerado;
        AtualizadoEm = DateTime.UtcNow;
    }

    public void MarcarAguardandoPagamento()
    {
        if (Status != StatusOrcamento.Gerado)
            throw new DomainException($"Orçamento {Id} precisa estar gerado para aguardar pagamento.");
        Status = StatusOrcamento.AguardandoPagamento;
        AtualizadoEm = DateTime.UtcNow;
    }

    public void MarcarAprovado()
    {
        Status = StatusOrcamento.Aprovado;
        AtualizadoEm = DateTime.UtcNow;
    }

    public void Cancelar(string motivo)
    {
        if (Status == StatusOrcamento.Aprovado)
            throw new DomainException("Orçamento já aprovado não pode ser cancelado.");
        Status = StatusOrcamento.Cancelado;
        MotivoFalha = motivo;
        AtualizadoEm = DateTime.UtcNow;
    }

    public void RegistrarFalha(string motivo)
    {
        Status = StatusOrcamento.Falhou;
        MotivoFalha = motivo;
        AtualizadoEm = DateTime.UtcNow;
    }
}
