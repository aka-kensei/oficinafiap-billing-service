namespace Oficina.Billing.Application.Interfaces;

/// <summary>
/// Abstração do Mercado Pago. A implementação concreta vive em Infrastructure
/// (Oficina.Billing.Infrastructure.MercadoPago.MercadoPagoGateway).
/// </summary>
public interface IMercadoPagoGateway
{
    Task<PreferenciaCriada> CriarPreferenciaAsync(Guid orcamentoId, decimal valorTotal, string descricao, string emailCliente, CancellationToken ct = default);
    Task<PagamentoConsultaResult> ConsultarPagamentoAsync(string mpPaymentId, CancellationToken ct = default);
}

public record PreferenciaCriada(
    string PreferenceId,
    string LinkPagamento,
    string? QrCodeBase64,
    DateTime ValidoAte);

public record PagamentoConsultaResult(
    string PaymentId,
    string Status,           // "approved", "rejected", "pending", "cancelled"
    decimal ValorPago,
    string MetodoPagamento,
    string? ExternalReference,
    string RawPayloadJson);
