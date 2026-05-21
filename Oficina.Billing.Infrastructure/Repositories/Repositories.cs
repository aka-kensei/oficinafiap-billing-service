using Microsoft.EntityFrameworkCore;
using Oficina.Billing.Domain.Entities;
using Oficina.Billing.Domain.Repositories;
using Oficina.Billing.Infrastructure.Database;

namespace Oficina.Billing.Infrastructure.Repositories;

public class OrcamentoRepository : IOrcamentoRepository
{
    private readonly BillingDbContext _ctx;
    public OrcamentoRepository(BillingDbContext ctx) => _ctx = ctx;

    public async Task AdicionarAsync(Orcamento orcamento) => await _ctx.Orcamentos.AddAsync(orcamento);

    public Task<Orcamento?> ObterPorIdAsync(Guid id) =>
        _ctx.Orcamentos.Include(o => o.Itens).FirstOrDefaultAsync(o => o.Id == id);

    public Task<Orcamento?> ObterPorCorrelationIdAsync(Guid correlationId) =>
        _ctx.Orcamentos.Include(o => o.Itens).FirstOrDefaultAsync(o => o.CorrelationId == correlationId);

    public Task<Orcamento?> ObterPorOrdemDeServicoAsync(Guid osId) =>
        _ctx.Orcamentos.Include(o => o.Itens).FirstOrDefaultAsync(o => o.OrdemDeServicoId == osId);

    public Task<Orcamento?> ObterPorPreferenceIdAsync(string preferenceId) =>
        _ctx.Orcamentos.FirstOrDefaultAsync(o => o.MercadoPagoPreferenceId == preferenceId);

    public Task AtualizarAsync(Orcamento orcamento)
    {
        _ctx.Orcamentos.Update(orcamento);
        return Task.CompletedTask;
    }
}

public class PagamentoRepository : IPagamentoRepository
{
    private readonly BillingDbContext _ctx;
    public PagamentoRepository(BillingDbContext ctx) => _ctx = ctx;

    public async Task AdicionarAsync(Pagamento pagamento) => await _ctx.Pagamentos.AddAsync(pagamento);
    public Task<Pagamento?> ObterPorIdAsync(Guid id) => _ctx.Pagamentos.FirstOrDefaultAsync(p => p.Id == id);
    public Task<Pagamento?> ObterPorMpPaymentIdAsync(string mpPaymentId) =>
        _ctx.Pagamentos.FirstOrDefaultAsync(p => p.MercadoPagoPaymentId == mpPaymentId);
    public Task<Pagamento?> ObterPorOrdemDeServicoAsync(Guid osId) =>
        _ctx.Pagamentos.FirstOrDefaultAsync(p => p.OrdemDeServicoId == osId);

    public Task AtualizarAsync(Pagamento pagamento)
    {
        _ctx.Pagamentos.Update(pagamento);
        return Task.CompletedTask;
    }
}
