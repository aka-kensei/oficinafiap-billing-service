using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oficina.Billing.Application.DTOs;
using Oficina.Billing.Domain.Repositories;

namespace Oficina.Billing.Api.Controllers;

[ApiController]
[Route("api/orcamentos")]
[Authorize]
public class OrcamentosController : ControllerBase
{
    private readonly IOrcamentoRepository _repository;

    public OrcamentosController(IOrcamentoRepository repository) => _repository = repository;

    [HttpGet("{osId:guid}")]
    public async Task<ActionResult<OrcamentoViewModel>> ObterPorOS(Guid osId)
    {
        var o = await _repository.ObterPorOrdemDeServicoAsync(osId);
        if (o == null) return NotFound();

        return Ok(new OrcamentoViewModel(
            o.Id, o.OrdemDeServicoId, o.ClienteId, o.ValorTotal, o.Status,
            o.LinkPagamento, o.QrCodeBase64, o.ValidoAte, o.CriadoEm));
    }
}
