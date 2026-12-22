<div align="center">

# Signal Flow

**Real-time chat on ASP.NET Core SignalR and Angular, from one server to many: typed hubs, secured groups, reconnects that recover, and a Redis backplane.**

[![.NET](https://github.com/dipjyotisikder/signalr-angular-chat/actions/workflows/dotnet.yml/badge.svg)](https://github.com/dipjyotisikder/signalr-angular-chat/actions/workflows/dotnet.yml)
[![Angular](https://github.com/dipjyotisikder/signalr-angular-chat/actions/workflows/angular.yml/badge.svg)](https://github.com/dipjyotisikder/signalr-angular-chat/actions/workflows/angular.yml)
[![Docker](https://github.com/dipjyotisikder/signalr-angular-chat/actions/workflows/docker.yml/badge.svg)](https://github.com/dipjyotisikder/signalr-angular-chat/actions/workflows/docker.yml)
<br>
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com)
[![Angular 22](https://img.shields.io/badge/Angular-22-DD0031)](https://angular.dev)
[![SignalR](https://img.shields.io/badge/SignalR-WebSockets-0f766e)](https://learn.microsoft.com/aspnet/core/signalr/introduction)
[![Docker | Podman](https://img.shields.io/badge/runs%20on-Docker%20%7C%20Podman-2496ED)](#quick-start)
[![License: MIT](https://img.shields.io/badge/license-MIT-0f766e)](LICENSE)

[Features](#features) · [Quick start](#quick-start) · [Architecture](#architecture) · [How it works](#how-it-works) · [Configuration](#configuration) · [Contributing](CONTRIBUTING.md) · [Changelog](CHANGELOG.md)

<br>

<img src="docs/images/chat.jpg" alt="Two browsers in the same conversation: a message sent in one appears in the other at once, with a typing indicator" width="900">

</div>

---

## Why this project

Most SignalR samples stop at one server broadcasting to everyone. A real chat needs more: only members may hear a conversation, a dropped connection must catch up on what it missed, and a second server must not split the room in two. Signal Flow is a small, complete app that does all of that, with tests that prove it.

## Features

- **Strongly typed hub.** `Hub<IChatClient>` means every call from the server to a page is checked by the compiler.
- **Secured groups.** One SignalR group per conversation. The hub checks membership before a connection joins, because every member of a group hears everything sent to it.
- **Save, then push.** A message is stored first, then sent to its group through `IHubContext`, so a page that misses the push still finds it on reload.
- **Typing indicators** for everyone in the conversation except the typist.
- **JWT for the API and the hub.** WebSockets can't carry headers, so the token comes in the query string, and the server reads it only for the hub.
- **Reconnects that recover.** The client refreshes its token before each connection, retries the first one, and after a reconnect rejoins its group and reloads the messages it missed.
- **Scale-out.** Two API servers behind Nginx with sticky sessions share every message through a Redis backplane.
- **Tested for real.** Integration tests start the API in memory and connect real SignalR clients.

## Quick start

### Docker

```bash
docker compose up --build
```

### Podman

```bash
podman compose up --build
```

`podman compose` runs the file through `docker-compose` or `podman-compose`. If it says no compose provider was found, install one first, for example `pip install podman-compose`.

`podman-compose` keeps running containers when an image changes, so after you change the code, add `--force-recreate`.

<details>
<summary><b>Podman on Windows or macOS: <code>localhost</code> doesn't answer?</b></summary>

<br>

A rootful Podman machine doesn't always forward ports to `localhost`. Open the app on the machine's own address instead:

```bash
podman machine ssh ip -4 addr show eth0    # use the inet address, for example http://172.23.52.128:4200
```

</details>

### Open it

| Address | What it is |
|---|---|
| http://localhost:4200 | The chat app, served by Nginx in front of both API servers |
| http://localhost:5001/swagger | API server 1 |
| http://localhost:5002/swagger | API server 2 |

Open the app in two browsers, sign in with two names, and open the same conversation. A message from one page appears on the other at once, even when the two pages are on different API servers.

<details>
<summary><b>See why the backplane matters</b></summary>

<br>

Set `ConnectionStrings__Redis` to `""` for both API servers in `docker-compose.yml`, then run `docker compose up -d` and try again. Each server now reaches only the pages connected to itself, so messages between the two servers are lost, without any error.

</details>

### Without containers

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Node.js 24](https://nodejs.org).

```bash
npm run setup          # restore .NET packages and install the client packages
npm run start:server   # API and hub on http://localhost:5000
npm run start:client   # Angular on http://localhost:4200
```

One server needs no Redis, because it keeps every connection in its own memory.

## Architecture

```mermaid
flowchart LR
    A["Browser A"] --> N
    B["Browser B"] --> N
    N["Nginx<br/>Angular app<br/>sticky sessions"] -->|"HTTP + WebSocket"| S1["API server 1<br/>ASP.NET Core + SignalR"]
    N -->|"HTTP + WebSocket"| S2["API server 2<br/>ASP.NET Core + SignalR"]
    S1 <-->|"backplane"| R[("Redis")]
    S2 <-->|"backplane"| R
    S1 --> D[("SQLite<br/>shared volume")]
    S2 --> D
```

Sticky sessions keep each browser on one server, because a SignalR connection must reach the server that negotiated it. Redis carries each hub message to every server, so a page gets it no matter which server holds its connection.

## How it works

Bob's page is connected to server 2. Alice posts through server 1:

```mermaid
sequenceDiagram
    autonumber
    participant B as Bob's page
    participant S2 as API server 2
    participant R as Redis
    participant S1 as API server 1
    participant A as Alice's page
    B->>S2: JoinConversation(7)
    S2->>S2: Check that Bob is a member, add him to group conversation-7
    A->>S1: POST /messaging/conversations/7/messages
    S1->>S1: Save the message
    S1->>R: MessageIsCreated to group conversation-7
    R->>S2: Forward to every server
    S2-->>B: MessageIsCreated(message)
    S1-->>A: MessageIsCreated(message)
```

A page joins a conversation in three steps. It opens the conversation through the API, which makes the user a member. It calls `JoinConversation` on the hub, which checks that membership and adds the connection to the group. Then it loads the messages, so nothing posted while it was joining is missed.

| Step | Where |
|---|---|
| The hub, and what it can call on a page | [`Hubs/ApplicationHub.cs`](src/server/signalr.api/Hubs/ApplicationHub.cs), [`Hubs/IChatClient.cs`](src/server/signalr.api/Hubs/IChatClient.cs) |
| The token for WebSockets, read from the query string | [`Program.cs`](src/server/signalr.api/Program.cs), `JwtBearerEvents.OnMessageReceived` |
| Saving a message, then pushing it to the group | [`MessagingModule/Services/MessageService.cs`](src/server/signalr.api/MessagingModule/Services/MessageService.cs) |
| The Redis backplane, on when `ConnectionStrings:Redis` is set | [`InfrastructureDependency.cs`](src/server/signalr.api/Infrastructure/DependencyInjection/InfrastructureDependency.cs) |
| Connect, retry, reconnect and rejoin in the browser | [`hub.services.ts`](src/client/src/app/shared/hub.services.ts) |
| Sticky sessions and WebSocket proxying | [`nginx.conf`](src/client/nginx.conf) |

## Configuration

| Setting | Default | What it does |
|---|---|---|
| `ConnectionStrings:SqLiteDb` | `Data Source=data.db` | The SQLite database file |
| `ConnectionStrings:Redis` | empty | Set it to turn on the Redis backplane |
| `Jwt:SecretKey` | a development key | Signs every token. Replace it before you deploy |
| `Jwt:AccessTokenMinutes` | `15` | How long an access token lasts |
| `AppConfiguration:AllowedOrigins` | `http://localhost:4200` | Origins allowed to call the API from another address |

Every setting can also come from an environment variable, with `__` in place of `:`, such as `Jwt__SecretKey`. Read [SECURITY.md](SECURITY.md) before you deploy.

## Tests

```bash
dotnet test SignalR.slnx
```

The tests start the real API in memory and connect real SignalR clients. They check that:

- the hub refuses visitors who are not signed in, and accepts the token from the query string
- a message reaches every member who joined its conversation, and no page that has another conversation open
- a non-member can't join a conversation's group, or post to it
- typing events reach the other members but skip the typist
- messages posted at the same moment each get their own ID

CI also builds both images, starts the whole stack, and checks it through Nginx.

## Project structure

```text
signalr-angular-chat/
├── src/
│   ├── server/
│   │   ├── signalr.api/          # ASP.NET Core 10 API and SignalR hub
│   │   │   ├── Hubs/             # ApplicationHub and IChatClient
│   │   │   ├── MessagingModule/  # conversations and messages
│   │   │   ├── UserModule/       # sign-in, tokens and users
│   │   │   └── Infrastructure/   # SignalR and the Redis backplane
│   │   └── signalr.test/         # integration tests (xUnit)
│   └── client/                   # Angular 22 app, and the Nginx config used in Docker
├── docker-compose.yml            # Redis, two API servers and Nginx
└── SignalR.slnx                  # solution file
```

## Built with

| Area | Technology |
|---|---|
| Server | ASP.NET Core 10, SignalR, EF Core with SQLite, JWT bearer authentication |
| Scale-out | Redis backplane, Nginx with sticky sessions |
| Client | Angular 22, `@microsoft/signalr`, Bootstrap 5 |
| Quality | xUnit integration tests, StyleCop Analyzers, GitHub Actions |

## Contributing

Issues and pull requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) for the setup, code style and the checks a change must pass. For security issues, see [SECURITY.md](SECURITY.md).

## License

Licensed under the [MIT License](LICENSE).

<div align="center">
<sub>Made by <a href="https://dipjyotisikder.com">Dipjyoti Sikder</a></sub>
</div>
