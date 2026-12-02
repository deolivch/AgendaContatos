# Agenda de contatos

Projeto de estudo full stack para gerenciamento de contatos. Reúne uma API REST em ASP.NET Core, persistência MongoDB, publicação assíncrona de eventos com RabbitMQ e uma interface web Vue. O código demonstra separação de responsabilidades, contratos entre camadas, validação, autenticação e testes.

> **Estado atual:** o backend oferece CRUD autenticado, validação e eventos de domínio via outbox. O frontend já possui login JWT, envio do token nas chamadas protegidas e retorno à tela de login quando a sessão expira. O `docker-compose.yml` da raiz sobe a stack integrada com MongoDB em replica set, RabbitMQ, API e frontend.

## Tecnologias

| Área | Tecnologias |
|---|---|
| Backend | C#, .NET 8, ASP.NET Core Web API, Swagger / OpenAPI |
| Dados | MongoDB 7, provider MongoDB para Entity Framework Core |
| Mensageria | RabbitMQ 3.13, publisher confirms, exchange topic, Outbox e Inbox idempotente |
| Validação e segurança | FluentValidation, JWT Bearer, CORS, rate limit no login, HSTS fora do ambiente de desenvolvimento |
| Frontend | Vue 3, JavaScript, Vite, PrimeVue 4, PrimeIcons |
| Testes | xUnit e Moq no backend; Vitest, Vue Test Utils e jsdom no frontend |
| Empacotamento | Docker, Docker Compose e Nginx para servir o build do frontend |

## Funcionalidades implementadas

### Backend

- CRUD de contatos: `GET /api/contacts`, `GET /api/contacts/{id}`, `POST`, `PUT`, `PATCH` e `DELETE`.
- Validação de nome, e-mail e telefone; normalização de nome e e-mail; e-mail único; respostas HTTP de validação, conflito e não encontrado.
- Emissão de JWT em `POST /api/auth/token`. As rotas de contatos exigem `Authorization: Bearer <token>`; o login limita tentativas por IP a cinco por minuto. `/health/live` e `/health/ready` são públicos para verificações de infraestrutura.
- Eventos `contacts.created`, `contacts.updated` e `contacts.deleted`, gravados na outbox junto da alteração de contato e publicados pelo relay no RabbitMQ.
- Inbox transacional (`MongoEventInbox`) para consumidores deduplicarem eventos pela identificação estável. A entrega do broker é pelo menos uma vez.

### Frontend

- Tabela de contatos com paginação, busca por nome/e-mail/telefone, formulário em diálogo para criar e editar, confirmação de exclusão e notificações de sucesso/erro.
- Cliente HTTP isolado em serviço, estado e casos de uso agrupados em composable, além de componentes Vue reutilizáveis.
- A tela de login consome `/api/auth/token`, guarda o token na sessão do navegador e envia o Bearer token nas requisições de contatos. Uma resposta 401 limpa a sessão e volta ao login.
- O cliente usa `GET`, `POST`, `PUT` e `DELETE`; a rota `PATCH` continua disponível apenas pela API.

## Conceitos e organização

O fluxo de escrita no backend é: controller HTTP → validação FluentValidation → command/query → dispatcher → handler → serviço de aplicação → contrato de repositório → MongoDB. Isso deixa o controller responsável pelo protocolo HTTP e as regras de aplicação em serviços especializados. Leituras e escritas têm interfaces distintas (`IContactReadRepository` e `IContactWriteRepository`).

O CQRS separa as intenções de consulta (`GetContactsQuery`, `GetContactQuery`) das operações que alteram estado (`CreateContactCommand`, `UpdateContactCommand`, `PatchContactCommand`, `DeleteContactCommand`). Neste projeto, os dois lados ainda usam o mesmo banco; CQRS aqui organiza o fluxo e não significa infraestrutura de leitura e escrita independente.

| Conceito | Onde aparece | O que ensina / vantagem |
|---|---|---|
| SOLID — responsabilidade única | Controllers, validators, handlers, services e repositories separados | Cada componente tem um motivo mais claro para mudar e fica mais simples de entender. |
| SOLID — aberto/fechado | Contratos de repositório e publisher | Implementações podem ser substituídas ou ampliadas por trás de interfaces. |
| SOLID — substituição de Liskov | Contratos como `IContactReadRepository` / `IEventPublisher` | Implementações devem respeitar os comportamentos esperados por seus consumidores. |
| SOLID — segregação de interfaces | Interfaces separadas para leitura e escrita | Consumidores não precisam depender de operações que não usam. |
| SOLID — inversão de dependência | Serviços e handlers recebem interfaces via injeção de dependência | Regras de aplicação dependem de abstrações, facilitando troca de adaptadores e testes com mocks. |
| DTOs e validação | Requests/Responses e FluentValidation | A API controla os dados de entrada e retorna erros estruturados sem expor diretamente a persistência. |
| Persistência por repositório | `ContactRepository` e `AgendaDbContext` | Isola consultas e comandos de dados da lógica de aplicação. |
| Outbox transacional | Contato e mensagem outbox persistidos na mesma transação MongoDB | Evita gravar a alteração sem registrar o evento correspondente; retry cobre falhas temporárias de publicação. |
| Inbox/idempotência | Registro de evento e efeitos do consumidor na mesma transação | Reduz efeitos duplicados quando o RabbitMQ reentrega uma mensagem. |
| Segurança em camadas | JWT, HTTPS/HSTS em produção, CORS, limite de login e configuração por ambiente | Demonstra autenticação, restrição de origem e controle básico de abuso; segredos devem vir de configuração segura. |
| Injeção de dependência | Registro explícito em `Program.cs` | Centraliza composição e facilita substituição de implementações. |
| Testes unitários | Serviços e validadores com xUnit/Moq; composables, componentes e serviço com Vitest | Verifica regras isoladas sem depender sempre do MongoDB ou da interface real. |
| Separação UI / estado / HTTP | componentes Vue, `useContacts` e `contacts.js` | A interface pode evoluir sem misturar apresentação, estado e chamadas de rede. |

As vantagens práticas desse conjunto são maior testabilidade, menor acoplamento, validação consistente e melhor recuperação de falhas na integração assíncrona. A contrapartida é mais arquivos, interfaces e configuração do que um CRUD mínimo; para um sistema pequeno, essa estrutura compensa quando o objetivo é praticar arquitetura ou preparar evolução.

## Estrutura

```text
backend/
  Agenda.Api/       API, domínio, CQRS, persistência, segurança e mensageria
  Agenda.Tests/     testes unitários do backend
  compose.rabbitmq.yaml  MongoDB em replica set, RabbitMQ e API (execução de backend)
frontend/
  src/components/   páginas e componentes Vue
  src/composables/  estado e operações da agenda
  src/services/     cliente HTTP
  Dockerfile        build Vite e publicação via Nginx
docker-compose.yml stack integrada: MongoDB, RabbitMQ, API e frontend
```

## Executar o backend e sua infraestrutura

Para executar a stack completa, instale Docker com Docker Compose. Para rodar os serviços fora dos containers, também são necessários .NET SDK 8 e Node.js 22+ com npm. Na raiz do projeto, configure as credenciais locais, crie a rede compartilhada uma vez e inicie MongoDB como replica set, RabbitMQ, API, frontend e exporter do Nginx:

```bash
export AUTH_USERNAME=admin
export AUTH_PASSWORD='senha-local-forte'
export AUTH_SIGNING_KEY='chave-local-com-pelo-menos-32-bytes'
docker network create monitoring
docker compose up --build
```

O Docker Compose constrói as imagens e coordena MongoDB para persistência, RabbitMQ para mensageria, API ASP.NET, frontend Vue servido pelo Nginx e exporter de métricas do Nginx. O MongoDB usa replica set para permitir as transações da outbox. A API só inicia depois que MongoDB e RabbitMQ passam pelas verificações de saúde; o frontend aguarda a API ficar saudável. O Nginx encaminha as chamadas `/api` do navegador para a API.

O Compose exige `AUTH_USERNAME`, `AUTH_PASSWORD`, `AUTH_SIGNING_KEY` e `PROMETHEUS_METRICS_TOKEN`; as duas chaves devem conter pelo menos 32 bytes. O token fica no `.env` da raiz e deve ser igual ao valor em `/home/dotnet/aulaDotNet/monitoramento/.env`. As credenciais de autenticação são as usadas na tela de login. A rede Docker `monitoring` é compartilhada com o Prometheus para que ele alcance a API e o exporter sem publicar suas portas de métricas no host. A configuração local do Compose também aceita:

| Variável | Padrão | Uso |
|---|---|---|
| `FRONTEND_PORT` | `8080` | Porta publicada para a interface web |
| `API_PORT` | `5080` | Porta publicada para a API e Swagger |
| `MONGODB_DATABASE` | `agenda` | Banco MongoDB utilizado pela API |
| `RABBITMQ_DEFAULT_USER` | `agenda` | Usuário local do RabbitMQ |
| `RABBITMQ_DEFAULT_PASS` | `agenda-dev-only-change-me` | Senha local do RabbitMQ |
| `RABBITMQ_EXCHANGE` / `RABBITMQ_QUEUE` | `agenda.events` | Exchange e fila de eventos |
| `AUTH_ISSUER` / `AUTH_AUDIENCE` | `Agenda.Api` / `Agenda.Client` | Emissor e público dos tokens JWT |

Os valores padrão de RabbitMQ são apenas para desenvolvimento local. Para parar os containers e preservar os dados, use `docker compose down`.

Frontend: <http://localhost:8080>; API: <http://localhost:5080>; Swagger: <http://localhost:5080/swagger>; liveness: <http://localhost:5080/health/live>; readiness: <http://localhost:5080/health/ready>. O frontend encaminha `/api` para a API pelo Nginx. Em servidor remoto, acesse `http://<ip-ou-hostname>:8080`; a porta 8080 (e 5080 para API/Swagger diretos) precisa estar liberada no firewall ou grupo de segurança. As portas do MongoDB e RabbitMQ ficam vinculadas ao loopback do host. RabbitMQ Management: <http://localhost:15672>.

`docker compose down` encerra e remove os containers, mantendo os dados nos volumes. `docker compose down -v` também remove os volumes e apaga os dados persistidos do MongoDB e RabbitMQ.

### Rebuild da stack

Quando houver mudanças no código ou nos Dockerfiles e for necessário reconstruir as imagens:

1. Na raiz do projeto, configure novamente as credenciais obrigatórias no terminal atual:

   ```bash
   export AUTH_USERNAME=admin
   export AUTH_PASSWORD='senha-local-forte'
   export AUTH_SIGNING_KEY='chave-local-com-pelo-menos-32-bytes'
   ```

2. Reconstrua as imagens e inicie ou atualize os containers:

   ```bash
   docker compose up --build -d
   ```

3. Confira o estado dos serviços:

   ```bash
   docker compose ps
   ```

4. Se precisar acompanhar a inicialização ou investigar falhas, consulte os logs:

   ```bash
   docker compose logs -f
   ```

Para reconstruir sem reutilizar camadas de cache, execute `docker compose build --no-cache` e depois `docker compose up -d`. O rebuild mantém os dados dos volumes. Use `docker compose down -v` somente se quiser apagar também os dados locais do MongoDB e do RabbitMQ.

Para desenvolvimento com a API na máquina, inicie somente os serviços de infraestrutura pelo compose do backend: entre em `backend` e execute `docker compose -f compose.rabbitmq.yaml up -d mongodb rabbitmq`. Inicie a API com .NET 8 e as configurações descritas em `backend/README.md`; use as credenciais RabbitMQ correspondentes às configuradas no compose. A API requer `Auth__Username`, `Auth__Password` e `Auth__SigningKey` (mínimo 32 bytes). Veja também `backend/Agenda.Api/README.messaging.md` para detalhes de mensageria.

## Executar o frontend

Requer Node.js 22+ e npm. Com a API disponível, em outro terminal:

```bash
cd frontend
npm install
npm run dev
```

Abra <http://localhost:5173>. `VITE_API_URL` configura a URL do serviço de contatos; por padrão, o cliente usa `/api` e o Vite encaminha para `http://localhost:5080` durante desenvolvimento (`VITE_API_PROXY_TARGET`). A URL da API deve corresponder ao backend em execução.

## Autenticação e acesso à API

Na interface, entre com `AUTH_USERNAME` e `AUTH_PASSWORD` definidos antes de iniciar o Compose. A API também permite obter o token diretamente:

```http
POST /api/auth/token
Content-Type: application/json

{"username":"admin","password":"senha-local-forte"}
```

As rotas de contatos exigem `Authorization: Bearer <accessToken>`. O frontend envia esse cabeçalho automaticamente e mantém o token em `sessionStorage`, limitado à sessão atual da aba. O Swagger também permite informar o token.

## API resumida

| Método | Rota | Resultado |
|---|---|---|
| POST | `/api/auth/token` | Emite JWT (público) |
| GET | `/api/contacts` | Lista contatos (autenticado) |
| GET | `/api/contacts/{id}` | Consulta um contato |
| POST | `/api/contacts` | Cria contato |
| PUT | `/api/contacts/{id}` | Substitui os campos do contato |
| PATCH | `/api/contacts/{id}` | Atualiza somente campos informados |
| DELETE | `/api/contacts/{id}` | Remove contato |
| GET | `/health/live` | Confirma que o processo da API responde (público) |
| GET | `/health/ready` | Confirma que MongoDB e RabbitMQ estão acessíveis (público) |

## Testes e build

```bash
dotnet test backend/Agenda.Tests/Agenda.Tests.csproj
cd frontend && npm test
cd frontend && npm run build
```

Os testes existentes focam serviços e validadores do backend e serviço, composable e formulário do frontend. Integração real com MongoDB/RabbitMQ e testes ponta a ponta do fluxo autenticado ainda podem ser acrescentados.

## Observabilidade

A observabilidade é composta por métricas, traces e logs centralizados. A stack fica em `monitoramento/compose.yaml`; a aplicação e seus exporters estão no Compose da raiz. Métricas HTTP da API e do Nginx, além das métricas do host, são coletadas pelo Prometheus e apresentadas no Grafana. A API envia traces via OTLP ao Tempo e Grafana Alloy encaminha os logs JSON dos containers ao Loki.

### Sinais e ferramentas

| Sinal / ferramenta | O que está instrumentado |
|---|---|
| Prometheus 3.5 | Scrape a cada 15 segundos; retenção de 15 dias; coleta API, Nginx, host, Prometheus e Alertmanager. |
| Métricas HTTP | `/metrics` expõe taxa de requisições e histogramas de duração; exige bearer token com pelo menos 32 bytes. |
| Métricas do Outbox | `agenda_outbox_pending_messages` mede eventos não publicados; `agenda_outbox_publish_attempts_total` conta sucesso e falha. |
| OpenTelemetry + Tempo | Traces de requisições ASP.NET Core, chamadas `HttpClient` e spans `outbox.publish`, exportados por OTLP. |
| Logs JSON + Alloy + Loki | Logs dos containers Docker enviados ao Loki, com `container_id`; logs da API incluem Trace ID, Span ID e Parent ID. Retenção de 7 dias. |
| Node Exporter | Métricas de CPU, memória e sistema do host Linux. |
| Nginx Exporter | Requisições e conexões do Nginx que serve o frontend. |
| Grafana | Fontes Prometheus, Loki e Tempo provisionadas; dashboard `Agenda - Visão geral`, incluindo métricas do Outbox. |

### Saúde, SLOs e alertas

A API tem dois endpoints públicos de health check. `/health/live` verifica somente se o processo responde. `/health/ready` verifica MongoDB e RabbitMQ e é usado pelo Docker para determinar quando a API está pronta para receber tráfego. Isso evita considerar saudável uma API sem suas dependências.

As regras de Prometheus em `monitoramento/prometheus/rules/agenda.yml` incluem indisponibilidade de alvo, erros HTTP 5xx, latência p95, memória baixa no host, backlog elevado e falhas de publicação do Outbox. Há indicadores iniciais de disponibilidade de 99,9% em 30 dias e latência: 95% das requisições abaixo de 300 ms. Ajuste limites e janelas conforme o comportamento esperado do serviço. O Alertmanager agrupa alertas e pode enviar e-mail via SMTP/TLS quando o segredo de app estiver provisionado.

### Iniciar e acessar

Crie as redes externas uma vez, caso ainda não existam. Defina as credenciais `AUTH_*` e `PROMETHEUS_METRICS_TOKEN` no `.env` da raiz. Configure `monitoramento/.env` com o mesmo `PROMETHEUS_METRICS_TOKEN` e uma senha forte em `GRAFANA_ADMIN_PASSWORD`; mantenha os arquivos privados (permissão `600`) e não compartilhe os valores dos segredos.

```bash
docker network inspect monitoring >/dev/null 2>&1 || docker network create monitoring
docker network inspect telemetry >/dev/null 2>&1 || docker network create telemetry
cd /home/dotnet/aulaDotNet
docker compose up --build -d
docker compose -f monitoramento/compose.yaml up -d
docker compose ps --all
docker compose -f monitoramento/compose.yaml ps --all
```

Grafana e Prometheus são publicados somente no loopback do host: `http://localhost:3000` e `http://localhost:9090`. Acesse remotamente por túnel SSH, sem expor essas portas diretamente:

```bash
ssh -L 3000:127.0.0.1:3000 -L 9090:127.0.0.1:9090 usuario@servidor
```

A API está disponível na porta configurada por `API_PORT` (padrão `5080`), e o frontend na porta `FRONTEND_PORT` (padrão `8080`). MongoDB e RabbitMQ publicam portas apenas no loopback. Para consultar logs, use `docker compose logs -f api` e `docker compose -f monitoramento/compose.yaml logs -f`. Confirme os alvos em Prometheus, em **Status → Targets**, e confira os painéis no dashboard do Grafana. O passo a passo também está em `monitoramento/README.md`.

### Boas práticas aplicadas e limites

- **Sinais complementares:** métricas ajudam a identificar frequência e duração, traces mostram o fluxo de uma requisição e logs registram eventos detalhados com IDs de correlação.
- **Baixa cardinalidade nas métricas:** labels de métricas do Outbox usam resultados limitados (`success`/`failure`); IDs de mensagem ficam nos traces/logs, não como labels Prometheus.
- **Acesso restrito:** `/metrics` exige token; Grafana e Prometheus ficam no loopback; MongoDB e RabbitMQ não são publicados para acesso externo. Para exposição remota, prefira VPN ou proxy HTTPS autenticado.
- **Configuração reproduzível e persistente:** fontes de dados, dashboard, regras e configurações são provisionados em arquivos; dados usam volumes Docker. `docker compose down -v` remove os volumes e o histórico persistido.
- **Retenção definida:** métricas por 15 dias, logs por 7 dias e traces por 72 horas; ajuste retenções conforme custo, privacidade e necessidades operacionais.
- **Verificação contínua:** verifique saúde dos containers, logs de inicialização, alvos Prometheus e alertas pendentes após mudanças na stack.

A instrumentação atual de traces cobre HTTP de entrada/saída e publicação do Outbox; operações MongoDB e entrega do contexto de trace aos consumidores RabbitMQ ainda podem receber instrumentação específica. Alertas por e-mail dependem do arquivo `monitoramento/secrets/gmail-app-password`, que não deve ser versionado.

## O que pode ser feito a partir do estado atual

1. **Validar ponta a ponta:** testes de integração com MongoDB replica set e RabbitMQ, teste de autenticação e teste de fluxo UI → API.
2. **Evoluir o produto:** paginação e ordenação no servidor, filtros persistentes, categorias/favoritos, importação/exportação e pesquisa avançada.
3. **Preparar implantação:** gestão de segredos, HTTPS, backups e retenção do MongoDB, instrumentação de operações MongoDB e propagação de traces aos consumidores RabbitMQ, além de política de retry/DLQ.

As opções acima são caminhos de evolução, não funcionalidades já entregues. Com Docker Compose, a stack atual oferece um fluxo completo de login e CRUD de contatos; o Swagger permite explorar as rotas da API e obter um JWT para uso manual.
