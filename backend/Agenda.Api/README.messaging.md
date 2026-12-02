# RabbitMQ messaging and idempotency

Contact commands write the contact and its Outbox event in one MongoDB transaction. `OutboxRelay` claims pending records, publishes persistent messages with RabbitMQ publisher confirms, and marks them published. Failed publishes are retried with exponential backoff. Message IDs are the persisted Outbox IDs and remain unchanged across retries.

Published event types:

- `contacts.created`
- `contacts.updated` (PUT and PATCH)
- `contacts.deleted`

The durable topic exchange is `agenda.events`; the durable queue `agenda.events` is bound to `contacts.#`. Event bodies are JSON envelopes with `eventId`, `eventType`, `occurredAtUtc`, and `data`.

## Local infrastructure

Start MongoDB as a single-node replica set and RabbitMQ:

```sh
docker compose -f compose.rabbitmq.yaml up -d
```

The MongoDB replica set is required for multi-document transactions. The API connection string defaults to `mongodb://localhost:27017/?replicaSet=rs0`. MongoDB and RabbitMQ ports are bound to localhost. RabbitMQ's default compose credentials are for local development only; set `RABBITMQ_DEFAULT_USER` and `RABBITMQ_DEFAULT_PASS` before deployment. The management UI is at `http://localhost:15672`.

The API can override RabbitMQ settings with `RabbitMq__Host`, `RabbitMq__Port`, `RabbitMq__Username`, `RabbitMq__Password`, `RabbitMq__VirtualHost`, `RabbitMq__Exchange`, and `RabbitMq__Queue`.

## Consumer idempotency

RabbitMQ can redeliver a message if the relay crashes after broker confirmation but before marking the Outbox row as published. Consumers must deduplicate by the stable `eventId`. `MongoEventInbox.ExecuteOnceAsync` stores a unique inbox record and runs consumer writes inside the same MongoDB transaction. Its callback receives the Mongo session; all effect writes must use that session and the same `MongoClient` for the inbox marker and business effect to be atomic. A duplicate ID returns `false` without running the callback.

Delivery is at least once; transactional Inbox processing makes effects once per event ID. It does not make repeated client commands with different event IDs equivalent.
