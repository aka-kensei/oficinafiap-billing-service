namespace Oficina.Contracts.Events;

// Os contratos abaixo são cópias exatas dos definidos no OS Service.
// Compartilham o mesmo namespace `Oficina.Contracts.Events` para que o MassTransit
// roteie cada mensagem pela mesma exchange RabbitMQ independente do micro origem.

public record ItemOrcamento(
    string Tipo,
    Guid Id,
    string Descricao,
    int Quantidade,
    decimal PrecoUnitario);

// ── Consumidos pelo Billing (vindos do OS Service) ─────────────────────

public record OrcamentoSolicitado(
    Guid CorrelationId,
    Guid OrdemDeServicoId,
    Guid ClienteId,
    string ClienteEmail,
    decimal ValorTotal,
    IReadOnlyList<ItemOrcamento> Itens,
    DateTime SolicitadoEm);

public record OSAprovadaPeloCliente(
    Guid CorrelationId,
    Guid OrdemDeServicoId,
    Guid OrcamentoId,
    DateTime AprovadaEm);

public record OSReprovadaPeloCliente(
    Guid CorrelationId,
    Guid OrdemDeServicoId,
    string? Motivo,
    DateTime ReprovadaEm);

// ── Publicados pelo Billing ────────────────────────────────────────────

public record OrcamentoGerado(
    Guid CorrelationId,
    Guid OrdemDeServicoId,
    Guid OrcamentoId,
    decimal ValorTotal,
    string LinkPagamentoMercadoPago,
    string? QrCodeBase64,
    DateTime ValidoAte,
    DateTime GeradoEm);

public record OrcamentoFalhou(
    Guid CorrelationId,
    Guid OrdemDeServicoId,
    string Motivo,
    DateTime FalhouEm);

public record PagamentoAprovado(
    Guid CorrelationId,
    Guid OrdemDeServicoId,
    Guid OrcamentoId,
    Guid PagamentoId,
    string MercadoPagoPaymentId,
    decimal ValorPago,
    DateTime AprovadoEm);

public record PagamentoRecusado(
    Guid CorrelationId,
    Guid OrdemDeServicoId,
    Guid OrcamentoId,
    string Motivo,
    DateTime RecusadoEm);
