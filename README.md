# oficinafiap-billing-service — Billing Service (orçamento + Mercado Pago)

> Microsserviço de **Orçamentos e Pagamentos** do sistema **Oficina FIAP** — Fase 4. Reage à Saga orquestrada pelo OS Service, gera preferências no **Mercado Pago** e confirma pagamentos via webhook.

---

## Papel na Saga

Este serviço é **reativo**, não orquestrador. Consome eventos do OS Service e publica os próprios sem decidir o fluxo global — o estado da Saga vive no OS Service.

```mermaid
sequenceDiagram
    participant OS as OS Service
    participant Bus as RabbitMQ
    participant Billing as Billing Service
    participant MP as Mercado Pago
    participant DB as PostgreSQL

    OS->>Bus: OrcamentoSolicitado
    Bus->>Billing: consume
    Billing->>DB: cria Orcamento (Pendente)
    Billing->>MP: POST /preferences (SDK)
    MP-->>Billing: preferenceId + initPoint
    Billing->>DB: marca Gerado + link MP
    Billing->>Bus: OrcamentoGerado
    Bus->>OS: avança Saga

    Note over MP: Cliente paga no link MP
    MP->>Billing: POST /api/pagamentos/webhook
    Billing->>MP: GET /payments/{id} (consulta status)
    MP-->>Billing: status=approved
    Billing->>DB: cria Pagamento + marca Orcamento Aprovado
    Billing->>Bus: PagamentoAprovado
    Bus->>OS: Saga → EmExecucao
```

---

## Tecnologias

| Item | Versão |
|---|---|
| .NET / ASP.NET Core | 8.0 |
| EF Core + Npgsql | 8.0 |
| PostgreSQL 16 | namespace `database-ns` |
| MassTransit + RabbitMQ | 8.3 |
| Mercado Pago SDK | 2.6.0 |
| Serilog JSON + Datadog APM | — |
| MassTransit Outbox (Postgres) | persistência de eventos pendentes |

---

## Domínio

| Agregado | Descrição |
|---|---|
| `Orcamento` | Snapshot da OS no momento da cobrança. Status: Pendente → Gerado → AguardandoPagamento → Aprovado/Cancelado/Falhou |
| `Pagamento` | Registro Mercado Pago. Payload completo do webhook em coluna `jsonb` (vantagem do Postgres). Status: Pendente → Aprovado/Recusado/Cancelado |
| `ItemOrcamentoSnapshot` | Cópia dos itens recebidos no evento (peças/serviços) |

---

## Eventos

### Consumidos (do OS Service)
| Evento | Ação |
|---|---|
| `OrcamentoSolicitado` | Cria Orçamento + chama `POST /preferences` MP + publica `OrcamentoGerado` (ou `OrcamentoFalhou`) |
| `OSAprovadaPeloCliente` | Marca Orçamento como `AguardandoPagamento` |
| `OSReprovadaPeloCliente` | Cancela Orçamento |

### Publicados
| Evento | Quando |
|---|---|
| `OrcamentoGerado` | Após criar preferência MP com sucesso |
| `OrcamentoFalhou` | Erro ao chamar Mercado Pago |
| `PagamentoAprovado` | Webhook MP retornou `status=approved` |
| `PagamentoRecusado` | Webhook MP retornou `status=rejected` ou `cancelled` |

---

## Endpoints

| Método | Rota | Auth | Descrição |
|---|---|---|---|
| `GET` | `/api/orcamentos/{osId}` | ✅ | Consulta orçamento por ID da OS |
| `GET` | `/api/pagamentos/{osId}` | ✅ | Consulta pagamento por ID da OS |
| `POST` | `/api/pagamentos/webhook` | ❌ público | Webhook Mercado Pago — recebe notificação, consulta status via SDK, publica evento |
| `GET` | `/health` / `/health/detail` | ❌ | Health checks (Postgres + RabbitMQ) |

---

## Idempotência

- **OrcamentoSolicitadoConsumer:** checa `ObterPorCorrelationIdAsync` antes de criar
- **WebhookPagamentoUseCase:** checa `ObterPorMpPaymentIdAsync` antes de processar (MP pode reenviar webhooks)
- **MassTransit Outbox** (Postgres) garante que eventos publicados não dupliquem em caso de falha entre commit e ack

---

## Como rodar localmente

**Pré-requisitos:** .NET 8 SDK, PostgreSQL local (ou pod do `oficinafiap-infra-db`), RabbitMQ rodando (cluster Kind via `oficinafiap-infra-k8s`).

```bash
# Configure o Postgres local — usuário billing_user, db billing_db
# Edite appsettings.Development.json com a senha

dotnet restore
dotnet ef migrations add InitialCreate -p Oficina.Billing.Infrastructure -s Oficina.Billing.Api
dotnet ef database update -p Oficina.Billing.Infrastructure -s Oficina.Billing.Api

dotnet run --project Oficina.Billing.Api
# Swagger: http://localhost:5001/swagger
```

**Configurar Mercado Pago:**
1. Crie conta TESTE em https://www.mercadopago.com.br/developers
2. Pegue o `Access Token` de **sandbox** (TEST-...)
3. Configure em `appsettings.Development.json` ou env var `MercadoPago__AccessToken`
4. Use ngrok para expor o webhook localmente:
   ```
   ngrok http 5001
   # Atualize NotificationUrl com o domínio do ngrok
   ```

---

## Deploy K8s

```bash
kubectl apply -f k8s/configmap.yaml
kubectl apply -f k8s/secrets.yaml          # crie a partir do secrets.example.yaml
kubectl apply -f k8s/deployment.yaml
kubectl apply -f k8s/service.yaml
kubectl apply -f k8s/hpa.yaml
kubectl apply -f k8s/ingressroute.yaml
```

---

## CI/CD

`build → testes → SonarCloud → docker push GHCR → deploy K8s`

Quality gate SonarCloud exige cobertura ≥ 80%.

---

## Repositórios do projeto Fase 4

| Repo | Função |
|---|---|
| [oficinafiap-os-service](https://github.com/aka-kensei/oficinafiap-os-service) | OS + orquestrador Saga |
| [oficinafiap-billing-service](https://github.com/aka-kensei/oficinafiap-billing-service) | **Este** — Orçamento + Mercado Pago |
| [oficinafiap-execucao-service](https://github.com/aka-kensei/oficinafiap-execucao-service) | Fila de execução + diagnóstico |
| [oficinafiap-lambda](https://github.com/aka-kensei/oficinafiap-lambda) | Auth serverless |
| [oficinafiap-infra-k8s](https://github.com/aka-kensei/oficinafiap-infra-k8s) | Cluster + RabbitMQ |
| [oficinafiap-infra-db](https://github.com/aka-kensei/oficinafiap-infra-db) | Manifestos SQL Server + PostgreSQL + MongoDB |
