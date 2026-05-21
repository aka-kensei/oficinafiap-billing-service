using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Oficina.Billing.Application.DTOs;
using Oficina.Billing.Application.Interfaces;
using Oficina.Billing.Application.UseCases;
using Oficina.Billing.Domain.Entities;
using Oficina.Billing.Domain.Enums;
using Oficina.Billing.Domain.Repositories;
using Oficina.Contracts.Events;
using Reqnroll;

namespace Oficina.Billing.Api.IntegrationTests.Steps;

[Binding]
public class PagamentoMercadoPagoSteps
{
    private readonly Mock<IOrcamentoRepository> _orcamentoRepo = new();
    private readonly Mock<IPagamentoRepository> _pagamentoRepo = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IMercadoPagoGateway> _mp = new();
    private readonly Mock<IPublishEndpoint> _publish = new();
    private readonly List<object> _eventos = new();

    private Orcamento _orcamento = null!;
    private WebhookPagamentoUseCase _useCase = null!;

    public PagamentoMercadoPagoSteps()
    {
        _publish
            .Setup(p => p.Publish(It.IsAny<It.IsAnyType>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback(new InvocationAction(inv => _eventos.Add(inv.Arguments[0])));

        _useCase = new WebhookPagamentoUseCase(
            _orcamentoRepo.Object, _pagamentoRepo.Object, _uow.Object,
            _mp.Object, _publish.Object, NullLogger<WebhookPagamentoUseCase>.Instance);
    }

    [Given(@"que existe um orçamento gerado com link MP ""(.*)""")]
    public void DadoOrcamentoGerado(string preferenceId)
    {
        _orcamento = new Orcamento(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "x@y.com", 250m);
        _orcamento.MarcarGerado(preferenceId, $"https://mp/{preferenceId}", null, DateTime.UtcNow.AddHours(24));

        _orcamentoRepo.Setup(r => r.ObterPorIdAsync(_orcamento.Id)).ReturnsAsync(_orcamento);
    }

    [When(@"o Mercado Pago envia um webhook com payment id ""(.*)"" e status ""(.*)""")]
    public async Task QuandoMpEnviaWebhook(string paymentId, string status)
    {
        _mp.Setup(m => m.ConsultarPagamentoAsync(paymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagamentoConsultaResult(
                PaymentId: paymentId,
                Status: status,
                ValorPago: 250m,
                MetodoPagamento: "pix",
                ExternalReference: _orcamento.Id.ToString(),
                RawPayloadJson: $"{{\"id\":\"{paymentId}\",\"status\":\"{status}\"}}"));

        _pagamentoRepo.Setup(r => r.ObterPorMpPaymentIdAsync(paymentId)).ReturnsAsync((Pagamento?)null);

        var input = new MercadoPagoWebhookInput("payment.updated", "payment", new MercadoPagoWebhookData(paymentId));
        await _useCase.ProcessarAsync(input);
    }

    [Then(@"o evento ""(.*)"" é publicado no barramento com o ID do MP")]
    public void EntaoEventoComIdMp(string nomeEvento)
    {
        nomeEvento.Should().Be(nameof(PagamentoAprovado));
        var evt = _eventos.OfType<PagamentoAprovado>().Should().ContainSingle().Subject;
        evt.MercadoPagoPaymentId.Should().NotBeNullOrEmpty();
    }

    [Then(@"o orçamento é marcado como ""(.*)""")]
    public void EntaoOrcamentoMarcadoComo(string statusEsperado)
    {
        _orcamento.Status.ToString().Should().Be(statusEsperado);
    }

    [Then(@"o evento ""(.*)"" é publicado no barramento")]
    public void EntaoEventoPublicado(string nomeEvento)
    {
        _eventos.Should().Contain(e => e.GetType().Name == nomeEvento);
    }
}
