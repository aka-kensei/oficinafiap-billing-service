using MassTransit;
using Microsoft.Extensions.Logging;
using Oficina.Billing.Application.Interfaces;
using Oficina.Billing.Domain.Repositories;
using Oficina.Contracts.Events;

namespace Oficina.Billing.Application.Consumers;

/// <summary>
/// Cliente reprovou o orçamento — Billing cancela o orçamento local
/// (em produção também cancelaria a preferência MP via API; aqui só marcamos como Cancelado).
/// </summary>
public class OSReprovadaPeloClienteConsumer : IConsumer<OSReprovadaPeloCliente>
{
    private readonly IOrcamentoRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<OSReprovadaPeloClienteConsumer> _logger;

    public OSReprovadaPeloClienteConsumer(IOrcamentoRepository repository, IUnitOfWork unitOfWork, ILogger<OSReprovadaPeloClienteConsumer> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OSReprovadaPeloCliente> context)
    {
        var msg = context.Message;
        var orcamento = await _repository.ObterPorCorrelationIdAsync(msg.CorrelationId);
        if (orcamento == null) return;

        orcamento.Cancelar(msg.Motivo ?? "Cliente reprovou o orçamento.");
        await _repository.AtualizarAsync(orcamento);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Orçamento {OrcamentoId} cancelado (reprovado pelo cliente).", orcamento.Id);
    }
}
