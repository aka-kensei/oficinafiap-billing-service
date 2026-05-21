#language: pt-BR
Funcionalidade: Pagamento via Mercado Pago
  Como Billing Service
  Quero processar o webhook do Mercado Pago e publicar PagamentoAprovado/PagamentoRecusado
  Para que a Saga do OS Service possa avançar a OS para EmExecucao ou voltar para AguardandoAprovacao

  Cenário: Webhook MP com status approved publica PagamentoAprovado
    Dado que existe um orçamento gerado com link MP "pref-123"
    Quando o Mercado Pago envia um webhook com payment id "9999" e status "approved"
    Então o evento "PagamentoAprovado" é publicado no barramento com o ID do MP
    E o orçamento é marcado como "Aprovado"

  Cenário: Webhook MP com status rejected publica PagamentoRecusado
    Dado que existe um orçamento gerado com link MP "pref-456"
    Quando o Mercado Pago envia um webhook com payment id "1234" e status "rejected"
    Então o evento "PagamentoRecusado" é publicado no barramento
