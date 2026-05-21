using MassTransit;
using Microsoft.Extensions.Logging;
using Oficina.Billing.Application.DTOs;
using Oficina.Billing.Application.Interfaces;
using Oficina.Billing.Domain.Entities;
using Oficina.Billing.Domain.Repositories;
using Oficina.Contracts.Events;

namespace Oficina.Billing.Application.UseCases;

/// <summary>
/// Recebe a notificação do Mercado Pago (`POST /api/pagamentos/webhook`),
/// consulta o status do pagamento via API e publica `PagamentoAprovado` ou `PagamentoRecusado`.
///
/// O webhook MP só envia a id — precisamos buscar o detalhe.
/// </summary>
public class WebhookPagamentoUseCase : IWebhookPagamentoUseCase
{
    private readonly IOrcamentoRepository _orcamentoRepo;
    private readonly IPagamentoRepository _pagamentoRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMercadoPagoGateway _mercadoPago;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<WebhookPagamentoUseCase> _logger;

    public WebhookPagamentoUseCase(
        IOrcamentoRepository orcamentoRepo,
        IPagamentoRepository pagamentoRepo,
        IUnitOfWork unitOfWork,
        IMercadoPagoGateway mercadoPago,
        IPublishEndpoint publishEndpoint,
        ILogger<WebhookPagamentoUseCase> logger)
    {
        _orcamentoRepo = orcamentoRepo;
        _pagamentoRepo = pagamentoRepo;
        _unitOfWork = unitOfWork;
        _mercadoPago = mercadoPago;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task ProcessarAsync(MercadoPagoWebhookInput input, CancellationToken ct = default)
    {
        if (!string.Equals(input.Type, "payment", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("Webhook MP ignorado (type={Type}).", input.Type);
            return;
        }

        var resultadoMp = await _mercadoPago.ConsultarPagamentoAsync(input.Data.Id, ct);
        if (string.IsNullOrWhiteSpace(resultadoMp.ExternalReference))
        {
            _logger.LogWarning("Webhook MP sem ExternalReference — impossível correlacionar OS.");
            return;
        }

        if (!Guid.TryParse(resultadoMp.ExternalReference, out var orcamentoId))
        {
            _logger.LogWarning("ExternalReference não é GUID válido: {Ref}", resultadoMp.ExternalReference);
            return;
        }

        var orcamento = await _orcamentoRepo.ObterPorIdAsync(orcamentoId);
        if (orcamento == null)
        {
            _logger.LogWarning("Orçamento {Id} não encontrado.", orcamentoId);
            return;
        }

        // Idempotência: se já processamos esse paymentId, atualiza payload mas não republica.
        var existente = await _pagamentoRepo.ObterPorMpPaymentIdAsync(resultadoMp.PaymentId);
        if (existente != null)
        {
            existente.AtualizarPayload(resultadoMp.RawPayloadJson);
            await _pagamentoRepo.AtualizarAsync(existente);
            await _unitOfWork.SaveChangesAsync();
            return;
        }

        var pagamento = new Pagamento(
            orcamentoId: orcamento.Id,
            ordemDeServicoId: orcamento.OrdemDeServicoId,
            mpPaymentId: resultadoMp.PaymentId,
            valorPago: resultadoMp.ValorPago,
            metodoPagamento: resultadoMp.MetodoPagamento,
            webhookPayloadJson: resultadoMp.RawPayloadJson);

        if (resultadoMp.Status == "approved")
        {
            pagamento.Aprovar();
            orcamento.MarcarAprovado();
            await _pagamentoRepo.AdicionarAsync(pagamento);
            await _orcamentoRepo.AtualizarAsync(orcamento);

            // Publish ANTES do SaveChanges para que o transactional outbox
            // (UseBusOutbox) grave a mensagem na mesma transacao do banco.
            await _publishEndpoint.Publish(new PagamentoAprovado(
                CorrelationId: orcamento.CorrelationId,
                OrdemDeServicoId: orcamento.OrdemDeServicoId,
                OrcamentoId: orcamento.Id,
                PagamentoId: pagamento.Id,
                MercadoPagoPaymentId: pagamento.MercadoPagoPaymentId,
                ValorPago: pagamento.ValorPago,
                AprovadoEm: pagamento.AprovadoEm!.Value), ct);

            await _unitOfWork.SaveChangesAsync();
        }
        else if (resultadoMp.Status is "rejected" or "cancelled")
        {
            pagamento.Recusar(resultadoMp.Status);
            await _pagamentoRepo.AdicionarAsync(pagamento);

            await _publishEndpoint.Publish(new PagamentoRecusado(
                CorrelationId: orcamento.CorrelationId,
                OrdemDeServicoId: orcamento.OrdemDeServicoId,
                OrcamentoId: orcamento.Id,
                Motivo: resultadoMp.Status,
                RecusadoEm: pagamento.RecusadoEm!.Value), ct);

            await _unitOfWork.SaveChangesAsync();
        }
        else
        {
            _logger.LogInformation("Pagamento {Id} em estado intermediário ({Status}) — aguardando próxima notificação.", resultadoMp.PaymentId, resultadoMp.Status);
            await _pagamentoRepo.AdicionarAsync(pagamento);
            await _unitOfWork.SaveChangesAsync();
        }
    }
}
