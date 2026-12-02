# Agenda Frontend

Interface da agenda de contatos, construída com Vue 3, Vite e PrimeVue.

## Requisitos

- Node.js 22 ou superior e npm para desenvolvimento local.
- Docker com Docker Compose para executar junto com a API e o MongoDB.

## Executar com Docker Compose

O serviço do frontend está configurado no `docker-compose.yml` da raiz do repositório. Na raiz do projeto, execute:

```bash
docker compose up --build
```

Acesse <http://localhost:8080>. O container serve a aplicação compilada pelo Nginx e encaminha `/api` para o serviço da API na rede interna do Compose. Assim, a interface usa a mesma origem do navegador e não depende de a API estar publicada em uma porta específica no host.

Para parar os serviços, use `Ctrl+C` e depois:

```bash
docker compose down
```

## Desenvolvimento local

Com a API disponível em `http://localhost:5080`, neste diretório execute:

```bash
npm install
npm run dev
```

O Vite informa no terminal o endereço local, normalmente <http://localhost:5173>. Configure a URL da API em `.env` usando `VITE_API_URL`; consulte `.env.example` como referência.

## Comandos

```bash
npm run dev       # servidor de desenvolvimento
npm run build     # build de produção em dist/
npm run preview   # prévia local do build
npm test          # testes unitários
npm run test:watch
```
