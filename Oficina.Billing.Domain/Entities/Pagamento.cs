using Oficina.Billing.Domain.Enums;
using Oficina.Billing.Domain.Exceptions;

namespace Oficina.Billing.Domain.Entities;

public class Pagamento
{
    public Guid Id { get; private set; }
    public Guid OrcamentoId { get; private set; }
    public Guid OrdemDeServicoId { get; private set; }
    public string MercadoPagoPaymentId { get; private set; } = string.Empty;
    public StatusPagamento Status { get; private set; }
    public decimal ValorPago { get; private set; }
    public string MetodoPagamento { get; private set; } = string.Empty;

    /// <summary>Payload completo do webhook Mercado Pago — armazenado como jsonb no Postgres.</summary>
    public string WebhookPayloadJson { get; private set; } = "{}";

    public DateTime CriadoEm { get; private set; }
    public DateTime? AprovadoEm { get; private set; }
    public DateTime? RecusadoEm { get; private set; }
    public string? MotivoRecusa { get; private set; }

    protected Pagamento() { }

    public Pagamento(Guid orcamentoId, Guid ordemDeServicoId, string mpPaymentId, decimal valorPago, string metodoPagamento, string webhookPayloadJson)
    {
        if (string.IsNullOrWhiteSpace(mpPaymentId))
            throw new DomainException("Mercado Pago payment ID é obrigatório.");

        Id = Guid.NewGuid();
        OrcamentoId = orcamentoId;
        OrdemDeServicoId = ordemDeServicoId;
        MercadoPagoPaymentId = mpPaymentId;
        ValorPago = valorPago;
        MetodoPagamento = metodoPagamento;
        WebhookPayloadJson = webhookPayloadJson;
        Status = StatusPagamento.Pendente;
        CriadoEm = DateTime.UtcNow;
    }

    public void Aprovar()
    {
        if (Status != StatusPagamento.Pendente)
            throw new DomainException($"Pagamento {Id} já processado.");
        Status = StatusPagamento.Aprovado;
        AprovadoEm = DateTime.UtcNow;
    }

    public void Recusar(string motivo)
    {
        if (Status != StatusPagamento.Pendente)
            throw new DomainException($"Pagamento {Id} já processado.");
        Status = StatusPagamento.Recusado;
        MotivoRecusa = motivo;
        RecusadoEm = DateTime.UtcNow;
    }

    public void Cancelar()
    {
        Status = StatusPagamento.Cancelado;
    }

    public void AtualizarPayload(string webhookPayloadJson)
    {
        WebhookPayloadJson = webhookPayloadJson;
    }
}
