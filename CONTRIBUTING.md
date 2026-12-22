# Contributing

Thanks for helping improve Signal Flow. This guide covers how to set up the project, how the code is organized, and the checks every change must pass.

## Contents

- [Ground rules](#ground-rules)
- [Set up](#set-up)
- [Project layout](#project-layout)
- [Code style](#code-style)
- [Checks before a pull request](#checks-before-a-pull-request)
- [Changing the database](#changing-the-database)
- [The changelog](#the-changelog)
- [Commits and pull requests](#commits-and-pull-requests)

## Ground rules

- **Keep it a clear example.** This project shows how real-time chat works with SignalR. A change should make that easier to see, not harder.
- **Real-time behavior needs a test.** If a change touches the hub, groups, or who receives what, add or update a test in `src/server/signalr.test`.
- **It must still scale out.** Anything the hub sends has to reach pages on every server, so check it with two servers and Redis (`docker compose up`).

## Set up

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Node.js 24](https://nodejs.org). Docker or Podman is only needed for the full stack.

```bash
npm run setup          # restore .NET packages and install the client packages
npm run start:server   # API and hub on http://localhost:5000
npm run start:client   # Angular on http://localhost:4200
```

## Project layout

| Path | What it holds |
|---|---|
| `src/server/signalr.api/Hubs/` | The hub, and `IChatClient` with the calls the server makes on a page |
| `src/server/signalr.api/MessagingModule/` | Conversations and messages: controller, services, models |
| `src/server/signalr.api/UserModule/` | Sign-in, tokens and users |
| `src/server/signalr.api/Infrastructure/` | SignalR and the Redis backplane |
| `src/server/signalr.test/` | Integration tests with real SignalR clients |
| `src/client/src/app/shared/hub.services.ts` | The browser side of the hub connection |
| `src/client/nginx.conf` | Sticky sessions and WebSocket proxying in Docker |

## Code style

- **C#:** follow [`.editorconfig`](.editorconfig). StyleCop Analyzers run in every build, and CI treats warnings as errors. Public members get a short `<summary>` in plain sentences.
- **TypeScript:** two-space indents, the Angular style guide, and the built-in control flow (`@if`, `@for`) in templates.
- **Comments say why**, not what the next line does.

## Checks before a pull request

Run these from the repository root. CI runs the same steps.

```bash
dotnet build SignalR.slnx -c Release -warnaserror   # no warnings
dotnet test SignalR.slnx                            # all tests pass
npm run build:client                                # production build of the client
docker compose up --build                           # the full stack still works
```

With the stack running, open http://localhost:4200 in two browsers, sign in as two users, and check that messages and typing show up on both.

## Changing the database

The API uses SQLite with EF Core migrations, applied when the app starts. After you change an entity, add a migration from the repository root:

```bash
dotnet ef migrations add <Name> --project src/server/signalr.api --output-dir Data/SqLite/Migrations --context SqLiteDataContext
```

## The changelog

Record every change that users or contributors would notice in [CHANGELOG.md](CHANGELOG.md), under **Unreleased**.

## Commits and pull requests

- **One change per commit.** Write a short imperative subject ("Rejoin the conversation after a reconnect"), and a body that says why when it isn't obvious.
- **Focused pull requests.** Keep each pull request to one topic, and fill in the template's checklist.
- **Credit.** Don't add generated-by or co-author trailers for tools.
