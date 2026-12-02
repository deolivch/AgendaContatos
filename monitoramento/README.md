# Monitoramento do servidor

Esta stack coleta métricas do Prometheus, do host Linux pelo Node Exporter, da API ASP.NET e do Nginx que serve o frontend. O Grafana provisiona a fonte Prometheus e o dashboard `Agenda - Visão geral`. A configuração de scrape fica em `../prometheus.yml`.

## Pré-requisitos

- Docker Engine e Docker Compose instalados no servidor.
- O diretório `/home/dotnet/aulaDotNet` com `prometheus.yml` disponível no mesmo host.
- As redes Docker compartilhadas `monitoring` e `telemetry`.
- `PROMETHEUS_METRICS_TOKEN` igual nos arquivos `.env` da raiz do projeto e deste diretório.

## Iniciar

Crie a rede compartilhada uma vez, se ainda não existir, e suba a aplicação e a stack de monitoramento. A API e o Nginx Exporter da aplicação precisam estar conectados à rede para aparecerem como `UP` no Prometheus.

```bash
docker network create monitoring
docker network create telemetry
cd /home/dotnet/aulaDotNet
docker compose up --build -d
cd /home/dotnet/aulaDotNet/monitoramento
docker compose up -d
docker compose ps
```

Na configuração atual, a senha administrativa do Grafana está em `/home/dotnet/aulaDotNet/monitoramento/.env`, com permissão restrita. O token de coleta também fica nos arquivos `.env`; mantenha ambos privados e sincronizados. O segredo SMTP deve ficar em `monitoramento/secrets/gmail-app-password`.

Prometheus e Grafana ficam publicados somente no loopback do servidor. Acesse localmente em `http://localhost:9090` e `http://localhost:3000`. Para acessar de outra máquina sem expor essas portas à rede, abra um túnel SSH:

```bash
ssh -L 3000:127.0.0.1:3000 -L 9090:127.0.0.1:9090 usuario@servidor
```

Depois, abra esses mesmos endereços no navegador local. No Grafana, entre com o usuário `admin` (ou o valor de `GRAFANA_ADMIN_USER`) e a senha configurada em `GRAFANA_ADMIN_PASSWORD`. A fonte de dados Prometheus já estará provisionada.

Em Prometheus, consulte **Status → Targets** e confirme que `prometheus`, `servidor`, `agenda-api`, `frontend-nginx` e `alertmanager` estão `UP`. A API separa `/health/live` (processo) de `/health/ready` (MongoDB e RabbitMQ). No Grafana, abra a pasta **Agenda** e o dashboard **Agenda - Visão geral**. Os dados de métricas são retidos por 15 dias.

## Atualizar e encerrar

Após alterar os arquivos de configuração, aplique as mudanças com:

```bash
docker compose up -d
```

Para acompanhar os logs, use `docker compose logs -f`. Para parar os containers mantendo as métricas e a configuração do Grafana, use `docker compose down`. `docker compose down -v` apaga os volumes e remove o histórico de métricas e os dados do Grafana.
