using Oficina.Billing.Domain.Entities;

namespace Oficina.Billing.Domain.Repositories;

public interface IPagamentoRepository
{
    Task AdicionarAsync(Pagamento pagamento);
    Task<Pagamento?> ObterPorIdAsync(Guid id);
    Task<Pagamento?> ObterPorMpPaymentIdAsync(string mpPaymentId);
    Task<Pagamento?> ObterPorOrdemDeServicoAsync(Guid osId);
    Task AtualizarAsync(Pagamento pagamento);
}
