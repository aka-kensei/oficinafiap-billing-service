using Oficina.Billing.Domain.Entities;

namespace Oficina.Billing.Domain.Repositories;

public interface IOrcamentoRepository
{
    Task AdicionarAsync(Orcamento orcamento);
    Task<Orcamento?> ObterPorIdAsync(Guid id);
    Task<Orcamento?> ObterPorCorrelationIdAsync(Guid correlationId);
    Task<Orcamento?> ObterPorOrdemDeServicoAsync(Guid osId);
    Task<Orcamento?> ObterPorPreferenceIdAsync(string preferenceId);
    Task AtualizarAsync(Orcamento orcamento);
}
