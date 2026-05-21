using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oficina.Billing.Application.DTOs;
using Oficina.Billing.Application.UseCases;
using Oficina.Billing.Domain.Repositories;

namespace Oficina.Billing.Api.Controllers;

[ApiController]
[Route("api/pagamentos")]
public class PagamentosController : ControllerBase
{
    private readonly IPagamentoRepository _repository;
    private readonly IWebhookPagamentoUseCase _webhookUseCase;

    public PagamentosController(IPagamentoRepository repository, IWebhookPagamentoUseCase webhookUseCase)
    {
        _repository = repository;
        _webhookUseCase = webhookUseCase;
    }

    [HttpGet("{osId:guid}")]
    [Authorize]
    public async Task<ActionResult<PagamentoViewModel>> ObterPorOS(Guid osId)
    {
        var p = await _repository.ObterPorOrdemDeServicoAsync(osId);
        if (p == null) return NotFound();

        return Ok(new PagamentoViewModel(
            p.Id, p.OrdemDeServicoId, p.OrcamentoId, p.MercadoPagoPaymentId,
            p.Status, p.ValorPago, p.MetodoPagamento, p.AprovadoEm, p.RecusadoEm));
    }

    /// <summary>
    /// Webhook do Mercado Pago — público (sem JWT). Em produção, validar via secret
    /// ou IP whitelist do MP. Para desafio acadêmico, está aberto.
    /// </summary>
    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook([FromBody] MercadoPagoWebhookInput input, CancellationToken ct)
    {
        await _webhookUseCase.ProcessarAsync(input, ct);
        return Ok();
    }
}
