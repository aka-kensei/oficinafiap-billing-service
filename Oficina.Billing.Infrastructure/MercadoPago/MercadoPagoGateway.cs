using System.Text.Json;
using MercadoPago.Client.Common;
using MercadoPago.Client.Payment;
using MercadoPago.Client.Preference;
using MercadoPago.Config;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oficina.Billing.Application.Interfaces;

namespace Oficina.Billing.Infrastructure.MercadoPago;

/// <summary>
/// Gateway concreto da integração Mercado Pago.
/// Usa o SDK oficial mercadopago-sdk (versão .NET 2.6.0).
/// </summary>
public class MercadoPagoGateway : IMercadoPagoGateway
{
    private readonly IConfiguration _config;
    private readonly ILogger<MercadoPagoGateway> _logger;

    public MercadoPagoGateway(IConfiguration config, ILogger<MercadoPagoGateway> logger)
    {
        _config = config;
        _logger = logger;

        var accessToken = _config["MercadoPago:AccessToken"];
        if (!string.IsNullOrWhiteSpace(accessToken))
            MercadoPagoConfig.AccessToken = accessToken;
    }

    public async Task<PreferenciaCriada> CriarPreferenciaAsync(
        Guid orcamentoId,
        decimal valorTotal,
        string descricao,
        string emailCliente,
        CancellationToken ct = default)
    {
        var notificationUrl = _config["MercadoPago:NotificationUrl"];

        var request = new PreferenceRequest
        {
            ExternalReference = orcamentoId.ToString(),
            Items = new List<PreferenceItemRequest>
            {
                new()
                {
                    Title = descricao,
                    Quantity = 1,
                    CurrencyId = "BRL",
                    UnitPrice = valorTotal
                }
            },
            Payer = new PreferencePayerRequest { Email = emailCliente },
            NotificationUrl = notificationUrl,
            ExpirationDateTo = DateTime.UtcNow.AddHours(24)
        };

        var client = new PreferenceClient();
        var preference = await client.CreateAsync(request, cancellationToken: ct);

        _logger.LogInformation("Preferência MP criada: {Id} para orçamento {OrcamentoId}", preference.Id, orcamentoId);

        return new PreferenciaCriada(
            PreferenceId: preference.Id,
            LinkPagamento: preference.InitPoint ?? preference.SandboxInitPoint ?? string.Empty,
            QrCodeBase64: null,
            ValidoAte: DateTime.UtcNow.AddHours(24));
    }

    public async Task<PagamentoConsultaResult> ConsultarPagamentoAsync(string mpPaymentId, CancellationToken ct = default)
    {
        var client = new PaymentClient();
        var payment = await client.GetAsync(long.Parse(mpPaymentId), cancellationToken: ct);

        var raw = JsonSerializer.Serialize(new
        {
            id = payment.Id,
            status = payment.Status,
            status_detail = payment.StatusDetail,
            transaction_amount = payment.TransactionAmount,
            payment_method_id = payment.PaymentMethodId,
            external_reference = payment.ExternalReference,
            date_approved = payment.DateApproved
        });

        return new PagamentoConsultaResult(
            PaymentId: payment.Id?.ToString() ?? mpPaymentId,
            Status: payment.Status ?? "unknown",
            ValorPago: payment.TransactionAmount ?? 0m,
            MetodoPagamento: payment.PaymentMethodId ?? string.Empty,
            ExternalReference: payment.ExternalReference,
            RawPayloadJson: raw);
    }
}
