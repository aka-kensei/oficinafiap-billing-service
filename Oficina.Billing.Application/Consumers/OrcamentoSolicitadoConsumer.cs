using MassTransit;
using Microsoft.Extensions.Logging;
using Oficina.Billing.Application.Interfaces;
using Oficina.Billing.Domain.Entities;
using Oficina.Billing.Domain.Repositories;
using Oficina.Contracts.Events;

namespace Oficina.Billing.Application.Consumers;

/// <summary>
/// Reage ao evento publicado pelo OS Service: cria um Orçamento local,
/// gera preferência no Mercado Pago, e publica `OrcamentoGerado` (ou `OrcamentoFalhou`).
/// </summary>
public class OrcamentoSolicitadoConsumer : IConsumer<OrcamentoSolicitado>
{
    private readonly IOrcamentoRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMercadoPagoGateway _mercadoPago;
    private readonly ILogger<OrcamentoSolicitadoConsumer> _logger;

    public OrcamentoSolicitadoConsumer(
        IOrcamentoRepository repository,
        IUnitOfWork unitOfWork,
        IMercadoPagoGateway mercadoPago,
        ILogger<OrcamentoSolicitadoConsumer> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _mercadoPago = mercadoPago;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrcamentoSolicitado> context)
    {
        var msg = context.Message;

        // Idempotência — se já recebemos esse correlationId, ignora.
        var existente = await _repository.ObterPorCorrelationIdAsync(msg.CorrelationId);
        if (existente != null)
        {
            _logger.LogInformation("Orçamento já existente para correlation {CorrelationId} — ignorando.", msg.CorrelationId);
            return;
        }

        var orcamento = new Orcamento(msg.CorrelationId, msg.OrdemDeServicoId, msg.ClienteId, msg.ClienteEmail, msg.ValorTotal);
        foreach (var item in msg.Itens)
            orcamento.AdicionarItem(item.Tipo, item.Id, item.Descricao, item.Quantidade, item.PrecoUnitario);

        await _repository.AdicionarAsync(orcamento);
        await _unitOfWork.SaveChangesAsync();

        try
        {
            var pref = await _mercadoPago.CriarPreferenciaAsync(
                orcamento.Id,
                msg.ValorTotal,
                $"OS {msg.OrdemDeServicoId} - Oficina FIAP",
                msg.ClienteEmail);

            orcamento.MarcarGerado(pref.PreferenceId, pref.LinkPagamento, pref.QrCodeBase64, pref.ValidoAte);
            await _repository.AtualizarAsync(orcamento);
            await _unitOfWork.SaveChangesAsync();

            await context.Publish(new OrcamentoGerado(
                CorrelationId: msg.CorrelationId,
                OrdemDeServicoId: msg.OrdemDeServicoId,
                OrcamentoId: orcamento.Id,
                ValorTotal: msg.ValorTotal,
                LinkPagamentoMercadoPago: pref.LinkPagamento,
                QrCodeBase64: pref.QrCodeBase64,
                ValidoAte: pref.ValidoAte,
                GeradoEm: DateTime.UtcNow));

            _logger.LogInformation("Orçamento {OrcamentoId} gerado para OS {OSId}.", orcamento.Id, msg.OrdemDeServicoId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao criar preferência MP para OS {OSId}.", msg.OrdemDeServicoId);
            orcamento.RegistrarFalha(ex.Message);
            await _repository.AtualizarAsync(orcamento);
            await _unitOfWork.SaveChangesAsync();

            await context.Publish(new OrcamentoFalhou(
                CorrelationId: msg.CorrelationId,
                OrdemDeServicoId: msg.OrdemDeServicoId,
                Motivo: ex.Message,
                FalhouEm: DateTime.UtcNow));
        }
    }
}
