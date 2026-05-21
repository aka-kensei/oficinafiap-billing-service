using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Oficina.Billing.Application.Consumers;
using Oficina.Billing.Application.Interfaces;
using Oficina.Billing.Domain.Entities;
using Oficina.Billing.Domain.Repositories;
using Oficina.Contracts.Events;
using Xunit;

namespace Oficina.Billing.Application.UnitTests.Consumers;

public class OrcamentoSolicitadoConsumerTests
{
    [Fact]
    public async Task Consume_FluxoFeliz_CriaOrcamentoEPublicaOrcamentoGerado()
    {
        var repo = new Mock<IOrcamentoRepository>();
        repo.Setup(r => r.ObterPorCorrelationIdAsync(It.IsAny<Guid>())).ReturnsAsync((Orcamento?)null);

        var uow = new Mock<IUnitOfWork>();
        var mp = new Mock<IMercadoPagoGateway>();
        mp.Setup(m => m.CriarPreferenciaAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PreferenciaCriada("pref-1", "https://mp.test/p", null, DateTime.UtcNow.AddHours(24)));

        await using var provider = new ServiceCollection()
            .AddSingleton(repo.Object)
            .AddSingleton(uow.Object)
            .AddSingleton(mp.Object)
            .AddSingleton(NullLogger<OrcamentoSolicitadoConsumer>.Instance)
            .AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<OrcamentoSolicitadoConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var msg = new OrcamentoSolicitado(
                CorrelationId: Guid.NewGuid(),
                OrdemDeServicoId: Guid.NewGuid(),
                ClienteId: Guid.NewGuid(),
                ClienteEmail: "cliente@email.com",
                ValorTotal: 250m,
                Itens: new List<ItemOrcamento>(),
                SolicitadoEm: DateTime.UtcNow);

            await harness.Bus.Publish(msg);

            (await harness.Consumed.Any<OrcamentoSolicitado>()).Should().BeTrue();
            (await harness.Published.Any<OrcamentoGerado>()).Should().BeTrue();
            repo.Verify(r => r.AdicionarAsync(It.IsAny<Orcamento>()), Times.Once);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task Consume_QuandoFalhaNoMercadoPago_PublicaOrcamentoFalhou()
    {
        var repo = new Mock<IOrcamentoRepository>();
        repo.Setup(r => r.ObterPorCorrelationIdAsync(It.IsAny<Guid>())).ReturnsAsync((Orcamento?)null);

        var uow = new Mock<IUnitOfWork>();
        var mp = new Mock<IMercadoPagoGateway>();
        mp.Setup(m => m.CriarPreferenciaAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("MP indisponível"));

        await using var provider = new ServiceCollection()
            .AddSingleton(repo.Object)
            .AddSingleton(uow.Object)
            .AddSingleton(mp.Object)
            .AddSingleton(NullLogger<OrcamentoSolicitadoConsumer>.Instance)
            .AddMassTransitTestHarness(x => x.AddConsumer<OrcamentoSolicitadoConsumer>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var msg = new OrcamentoSolicitado(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                "c@e.com", 100m, new List<ItemOrcamento>(), DateTime.UtcNow);

            await harness.Bus.Publish(msg);

            (await harness.Published.Any<OrcamentoFalhou>()).Should().BeTrue();
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task Consume_QuandoOrcamentoJaExiste_NaoCriaDuplicado()
    {
        var existente = new Orcamento(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "x@e.com", 100m);
        var repo = new Mock<IOrcamentoRepository>();
        repo.Setup(r => r.ObterPorCorrelationIdAsync(It.IsAny<Guid>())).ReturnsAsync(existente);

        var uow = new Mock<IUnitOfWork>();
        var mp = new Mock<IMercadoPagoGateway>();

        await using var provider = new ServiceCollection()
            .AddSingleton(repo.Object)
            .AddSingleton(uow.Object)
            .AddSingleton(mp.Object)
            .AddSingleton(NullLogger<OrcamentoSolicitadoConsumer>.Instance)
            .AddMassTransitTestHarness(x => x.AddConsumer<OrcamentoSolicitadoConsumer>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            await harness.Bus.Publish(new OrcamentoSolicitado(
                existente.CorrelationId, Guid.NewGuid(), Guid.NewGuid(),
                "x@e.com", 100m, new List<ItemOrcamento>(), DateTime.UtcNow));

            (await harness.Consumed.Any<OrcamentoSolicitado>()).Should().BeTrue();
            repo.Verify(r => r.AdicionarAsync(It.IsAny<Orcamento>()), Times.Never);
            mp.Verify(m => m.CriarPreferenciaAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }
        finally
        {
            await harness.Stop();
        }
    }
}
