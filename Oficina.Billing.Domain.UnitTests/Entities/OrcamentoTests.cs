using FluentAssertions;
using Oficina.Billing.Domain.Entities;
using Oficina.Billing.Domain.Enums;
using Oficina.Billing.Domain.Exceptions;
using Xunit;

namespace Oficina.Billing.Domain.UnitTests.Entities;

public class OrcamentoTests
{
    private static Orcamento Criar(decimal valor = 100m)
        => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "cliente@email.com", valor);

    [Fact]
    public void Construtor_CriaOrcamentoComStatusPendente()
    {
        var o = Criar();
        o.Status.Should().Be(StatusOrcamento.Pendente);
        o.Id.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Construtor_ComValorNaoPositivo_LancaDomainException(decimal valor)
    {
        var act = () => Criar(valor);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void MarcarGerado_QuandoPendente_AtualizaStatusELink()
    {
        var o = Criar();
        var validade = DateTime.UtcNow.AddHours(24);
        o.MarcarGerado("pref-123", "https://mp.test/pay/123", "qrBase64", validade);

        o.Status.Should().Be(StatusOrcamento.Gerado);
        o.MercadoPagoPreferenceId.Should().Be("pref-123");
        o.LinkPagamento.Should().Be("https://mp.test/pay/123");
        o.QrCodeBase64.Should().Be("qrBase64");
    }

    [Fact]
    public void MarcarGerado_QuandoJaGerado_LancaDomainException()
    {
        var o = Criar();
        o.MarcarGerado("p", "l", null, DateTime.UtcNow);

        var act = () => o.MarcarGerado("p2", "l2", null, DateTime.UtcNow);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void MarcarAguardandoPagamento_QuandoGerado_OK()
    {
        var o = Criar();
        o.MarcarGerado("p", "l", null, DateTime.UtcNow);

        o.MarcarAguardandoPagamento();

        o.Status.Should().Be(StatusOrcamento.AguardandoPagamento);
    }

    [Fact]
    public void MarcarAguardandoPagamento_QuandoPendente_LancaDomainException()
    {
        var o = Criar();
        var act = () => o.MarcarAguardandoPagamento();
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Cancelar_QuandoNaoAprovado_TransicionaParaCancelado()
    {
        var o = Criar();
        o.Cancelar("Cliente reprovou");

        o.Status.Should().Be(StatusOrcamento.Cancelado);
        o.MotivoFalha.Should().Be("Cliente reprovou");
    }

    [Fact]
    public void Cancelar_QuandoAprovado_LancaDomainException()
    {
        var o = Criar();
        o.MarcarGerado("p", "l", null, DateTime.UtcNow);
        o.MarcarAguardandoPagamento();
        o.MarcarAprovado();

        var act = () => o.Cancelar("motivo");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AdicionarItem_AdicionaItensComValorCorreto()
    {
        var o = Criar();
        o.AdicionarItem("Peca", Guid.NewGuid(), "Filtro", 2, 40m);
        o.AdicionarItem("Servico", Guid.NewGuid(), "Troca", 1, 100m);

        o.Itens.Should().HaveCount(2);
    }

    [Fact]
    public void RegistrarFalha_MarcaStatusFalhouComMotivo()
    {
        var o = Criar();
        o.RegistrarFalha("MP indisponível");

        o.Status.Should().Be(StatusOrcamento.Falhou);
        o.MotivoFalha.Should().Be("MP indisponível");
    }
}
