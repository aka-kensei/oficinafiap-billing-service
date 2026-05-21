using FluentAssertions;
using Oficina.Billing.Domain.Entities;
using Oficina.Billing.Domain.Enums;
using Oficina.Billing.Domain.Exceptions;
using Xunit;

namespace Oficina.Billing.Domain.UnitTests.Entities;

public class PagamentoTests
{
    private static Pagamento Criar() => new(Guid.NewGuid(), Guid.NewGuid(), "mp-123", 100m, "pix", "{}");

    [Fact]
    public void Construtor_CriaPagamentoComStatusPendente()
    {
        var p = Criar();
        p.Status.Should().Be(StatusPagamento.Pendente);
        p.MercadoPagoPaymentId.Should().Be("mp-123");
    }

    [Fact]
    public void Construtor_ComMpPaymentIdVazio_LancaDomainException()
    {
        var act = () => new Pagamento(Guid.NewGuid(), Guid.NewGuid(), "", 100m, "pix", "{}");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Aprovar_QuandoPendente_TransicionaEPreencheData()
    {
        var p = Criar();
        p.Aprovar();

        p.Status.Should().Be(StatusPagamento.Aprovado);
        p.AprovadoEm.Should().NotBeNull();
    }

    [Fact]
    public void Aprovar_QuandoJaAprovado_LancaDomainException()
    {
        var p = Criar();
        p.Aprovar();

        var act = () => p.Aprovar();
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Recusar_QuandoPendente_PreencheMotivoEData()
    {
        var p = Criar();
        p.Recusar("Cartão negado");

        p.Status.Should().Be(StatusPagamento.Recusado);
        p.MotivoRecusa.Should().Be("Cartão negado");
        p.RecusadoEm.Should().NotBeNull();
    }

    [Fact]
    public void AtualizarPayload_SubstituiPayloadJson()
    {
        var p = Criar();
        p.AtualizarPayload(@"{""status"":""approved""}");

        p.WebhookPayloadJson.Should().Contain("approved");
    }
}
