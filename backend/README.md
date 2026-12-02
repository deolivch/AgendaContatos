# Agenda API

API REST para gerenciamento de contatos, construída com ASP.NET Core 8, MongoDB e RabbitMQ. A solução contém a API e um projeto de testes automatizados.

## Estrutura

```text
Agenda.Api/
├── Auth/          # Emissão de tokens JWT
├── Controllers/   # Endpoints HTTP e tradução de resultados para respostas HTTP
├── CQRS/          # Comandos, consultas, dispatcher e handlers
├── Data/          # Contexto de persistência MongoDB/EF Core
├── Domain/        # Entidades do domínio
├── DTOs/          # Modelos de entrada e saída da API
├── Messaging/     # Eventos, outbox, relay RabbitMQ e inbox idempotente
├── Repositories/  # Persistência e contratos de leitura/escrita
├── Services/      # Regras de aplicação para leitura e escrita
└── Validators/    # Validação dos requests
Agenda.Tests/      # Testes unitários
compose.rabbitmq.yaml
```

### Fluxo de uma requisição

1. `ContactsController` recebe a requisição HTTP e valida o DTO com FluentValidation.
2. O controller envia uma query ou command ao `IDispatcher`.
3. O dispatcher localiza o handler CQRS correspondente.
4. Os handlers usam `IContactReadService` ou `IContactWriteService`; os serviços dependem dos contratos de repositório apropriados.
5. `ContactRepository` usa `AgendaDbContext` para acessar o MongoDB. Nas escritas, o contato e o evento outbox são gravados na mesma transação.
6. `OutboxRelay` publica eventos pendentes no RabbitMQ. `MongoEventInbox` oferece suporte a processamento idempotente por consumidores.

Leitura e escrita têm contratos separados para reduzir dependências desnecessárias. A configuração de implementações fica em `Program.cs`.

## Requisitos

- .NET SDK 8
- Docker e Docker Compose

## Configuração e execução com Docker

O Compose inicia MongoDB, RabbitMQ e a API. O MongoDB é configurado como replica set, necessário para as transações da outbox. Defina as credenciais de autenticação antes de iniciar; a chave de assinatura deve ter pelo menos 32 bytes:

```sh
export AUTH_USERNAME=admin
export AUTH_PASSWORD='troque-esta-senha'
export AUTH_SIGNING_KEY='chave-local-com-pelo-menos-32-bytes'
export PROMETHEUS_METRICS_TOKEN='token-compartilhado-com-prometheus-com-pelo-menos-32-bytes'
docker compose -f compose.rabbitmq.yaml up --build -d
```

A API estará em `http://localhost:8080`; Swagger fica em `/swagger` e o endpoint de saúde em `/health`. O compose usa `agenda` e `agenda-dev-only-change-me` como credenciais locais do RabbitMQ e configura os endereços dos serviços pela rede interna. Não use credenciais de desenvolvimento em produção.

Para subir somente MongoDB e RabbitMQ e executar a API com o SDK instalado na máquina:

```sh
docker compose -f compose.rabbitmq.yaml up -d mongodb rabbitmq
ConnectionStrings__MongoDb='mongodb://localhost:27017/?replicaSet=rs0' \
RabbitMq__Username=agenda \
RabbitMq__Password='agenda-dev-only-change-me' \
Auth__Username="$AUTH_USERNAME" \
Auth__Password="$AUTH_PASSWORD" \
Auth__SigningKey="$AUTH_SIGNING_KEY" \
Metrics__BearerToken="$PROMETHEUS_METRICS_TOKEN" \
dotnet run --project Agenda.Api
```

No Compose, os valores podem ser ajustados pelas variáveis `MONGODB_DATABASE`, `RABBITMQ_DEFAULT_USER`, `RABBITMQ_DEFAULT_PASS`, `RABBITMQ_EXCHANGE`, `RABBITMQ_QUEUE`, `AUTH_ISSUER`, `AUTH_AUDIENCE` e `FRONTEND_ORIGIN`.

A autenticação é JWT: obtenha um token em `POST /api/auth/token` enviando `{"username":"...","password":"..."}` e use `Authorization: Bearer <token>` nas rotas protegidas.

## Rotas de contatos

| Método | Rota | Operação |
|---|---|---|
| GET | `/api/contacts` | Lista contatos |
| GET | `/api/contacts/{id}` | Consulta contato |
| POST | `/api/contacts` | Cria contato |
| PUT | `/api/contacts/{id}` | Substitui os dados do contato |
| PATCH | `/api/contacts/{id}` | Atualiza campos informados |
| DELETE | `/api/contacts/{id}` | Remove contato |

## Build e testes

```sh
dotnet build Agenda.Api/Agenda.Api.csproj
dotnet test Agenda.Tests/Agenda.Tests.csproj
```

## Mensageria

Os eventos publicados são `contacts.created`, `contacts.updated` e `contacts.deleted`. O exchange e a fila padrão são `agenda.events`; as configurações RabbitMQ podem ser substituídas com `RabbitMq__Host`, `RabbitMq__Port`, `RabbitMq__Username`, `RabbitMq__Password`, `RabbitMq__VirtualHost`, `RabbitMq__Exchange` e `RabbitMq__Queue`.

A entrega é pelo menos uma vez. Consumidores devem deduplicar pelo `eventId`; consulte [Agenda.Api/README.messaging.md](Agenda.Api/README.messaging.md) para detalhes sobre relay, retries e uso da inbox transacional.
