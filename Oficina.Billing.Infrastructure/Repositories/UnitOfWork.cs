using Oficina.Billing.Application.Interfaces;
using Oficina.Billing.Infrastructure.Database;

namespace Oficina.Billing.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly BillingDbContext _context;
    public UnitOfWork(BillingDbContext context) => _context = context;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);
}
