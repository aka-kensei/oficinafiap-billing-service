using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Billing.Domain.Entities;

namespace Oficina.Billing.Infrastructure.Configurations;

public class OrcamentoConfiguration : IEntityTypeConfiguration<Orcamento>
{
    public void Configure(EntityTypeBuilder<Orcamento> b)
    {
        b.ToTable("orcamentos");
        b.HasKey(o => o.Id);
        b.Property(o => o.CorrelationId).IsRequired();
        b.HasIndex(o => o.CorrelationId).IsUnique();
        b.HasIndex(o => o.OrdemDeServicoId);
        b.HasIndex(o => o.MercadoPagoPreferenceId);

        b.Property(o => o.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(o => o.ValorTotal).HasColumnType("numeric(18,2)");
        b.Property(o => o.ClienteEmail).HasMaxLength(200);
        b.Property(o => o.MercadoPagoPreferenceId).HasMaxLength(120);
        b.Property(o => o.LinkPagamento).HasMaxLength(500);
        b.Property(o => o.QrCodeBase64);
        b.Property(o => o.MotivoFalha).HasMaxLength(500);

        b.HasMany(o => o.Itens).WithOne().HasForeignKey(i => i.OrcamentoId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ItemOrcamentoSnapshotConfiguration : IEntityTypeConfiguration<ItemOrcamentoSnapshot>
{
    public void Configure(EntityTypeBuilder<ItemOrcamentoSnapshot> b)
    {
        b.ToTable("itens_orcamento");
        b.HasKey(i => i.Id);
        b.Property(i => i.Tipo).IsRequired().HasMaxLength(40);
        b.Property(i => i.Descricao).IsRequired().HasMaxLength(200);
        b.Property(i => i.PrecoUnitario).HasColumnType("numeric(18,2)");
    }
}

public class PagamentoConfiguration : IEntityTypeConfiguration<Pagamento>
{
    public void Configure(EntityTypeBuilder<Pagamento> b)
    {
        b.ToTable("pagamentos");
        b.HasKey(p => p.Id);
        b.Property(p => p.MercadoPagoPaymentId).IsRequired().HasMaxLength(120);
        b.HasIndex(p => p.MercadoPagoPaymentId).IsUnique();
        b.HasIndex(p => p.OrdemDeServicoId);
        b.HasIndex(p => p.OrcamentoId);

        b.Property(p => p.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(p => p.ValorPago).HasColumnType("numeric(18,2)");
        b.Property(p => p.MetodoPagamento).HasMaxLength(60);
        b.Property(p => p.MotivoRecusa).HasMaxLength(500);

        // Payload completo do webhook MP — armazena como jsonb (vantagem do Postgres)
        b.Property(p => p.WebhookPayloadJson).HasColumnType("jsonb");
    }
}
