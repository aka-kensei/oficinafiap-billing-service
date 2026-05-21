using MassTransit;
using Microsoft.Extensions.Logging;
using Oficina.Billing.Application.Interfaces;
using Oficina.Billing.Domain.Repositories;
using Oficina.Contracts.Events;

namespace Oficina.Billing.Application.Consumers;

/// <summary>
/// Cliente aprovou o orçamento — Billing apenas registra a transição local
/// (status Gerado → AguardandoPagamento). O pagamento será confirmado pelo webhook MP.
/// </summary>
public class OSAprovadaPeloClienteConsumer : IConsumer<OSAprovadaPeloCliente>
{
    private readonly IOrcamentoRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<OSAprovadaPeloClienteConsumer> _logger;

    public OSAprovadaPeloClienteConsumer(IOrcamentoRepository repository, IUnitOfWork unitOfWork, ILogger<OSAprovadaPeloClienteConsumer> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OSAprovadaPeloCliente> context)
    {
        var msg = context.Message;
        var orcamento = await _repository.ObterPorCorrelationIdAsync(msg.CorrelationId);
        if (orcamento == null)
        {
            _logger.LogWarning("Orçamento não encontrado para correlation {CorrelationId}.", msg.CorrelationId);
            return;
        }

        orcamento.MarcarAguardandoPagamento();
        await _repository.AtualizarAsync(orcamento);
        await _unitOfWork.SaveChangesAsync();
    }
}
