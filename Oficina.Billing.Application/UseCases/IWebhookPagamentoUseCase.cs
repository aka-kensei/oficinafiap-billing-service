using Oficina.Billing.Application.DTOs;

namespace Oficina.Billing.Application.UseCases;

public interface IWebhookPagamentoUseCase
{
    Task ProcessarAsync(MercadoPagoWebhookInput input, CancellationToken ct = default);
}
