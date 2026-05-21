using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oficina.Billing.Application.Consumers;
using Oficina.Billing.Infrastructure.Database;

namespace Oficina.Billing.Infrastructure.Messaging;

public static class MassTransitSetup
{
    public static IServiceCollection AddBillingMassTransit(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMassTransit(x =>
        {
            x.SetKebabCaseEndpointNameFormatter();

            x.AddConsumer<OrcamentoSolicitadoConsumer>();
            x.AddConsumer<OSAprovadaPeloClienteConsumer>();
            x.AddConsumer<OSReprovadaPeloClienteConsumer>();

            x.AddEntityFrameworkOutbox<BillingDbContext>(o =>
            {
                o.UsePostgres();
                o.UseBusOutbox();
            });

            x.UsingRabbitMq((ctx, cfg) =>
            {
                cfg.Host(configuration["RabbitMq:Host"] ?? "rabbitmq.messaging-ns.svc.cluster.local", h =>
                {
                    h.Username(configuration["RabbitMq:Username"] ?? "oficina");
                    h.Password(configuration["RabbitMq:Password"] ?? string.Empty);
                });

                cfg.ConfigureEndpoints(ctx);
            });
        });

        return services;
    }
}
