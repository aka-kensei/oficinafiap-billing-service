using Oficina.Billing.Domain.Enums;

namespace Oficina.Billing.Application.DTOs;

public record OrcamentoViewModel(
    Guid Id,
    Guid OrdemDeServicoId,
    Guid ClienteId,
    decimal ValorTotal,
    StatusOrcamento Status,
    string? LinkPagamento,
    string? QrCodeBase64,
    DateTime? ValidoAte,
    DateTime CriadoEm);

public record PagamentoViewModel(
    Guid Id,
    Guid OrdemDeServicoId,
    Guid OrcamentoId,
    string MercadoPagoPaymentId,
    StatusPagamento Status,
    decimal ValorPago,
    string MetodoPagamento,
    DateTime? AprovadoEm,
    DateTime? RecusadoEm);

public record MercadoPagoWebhookInput(string Action, string Type, MercadoPagoWebhookData Data);

public record MercadoPagoWebhookData(string Id);
