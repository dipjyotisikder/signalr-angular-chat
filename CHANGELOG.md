# Changelog

All notable changes to this project are recorded here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses [Semantic Versioning](https://semver.org).

## [Unreleased]

## [1.0.0] - 2026-12-22

The first release: a real-time chat on ASP.NET Core 10 SignalR and Angular 22 that scales out to several servers.

### Added

- **Strongly typed hub.** `ApplicationHub` is a `Hub<IChatClient>`, so every call from the server to a page is checked by the compiler.
- **Conversation groups with an access check.** A page joins one SignalR group per conversation, and only after the hub checks that its user is a member.
- **Messages pushed after they are saved.** `MessageService` saves a message, then sends it to the conversation's group through `IHubContext`.
- **Typing indicators** that go to everyone in the conversation except the typist.
- **JWT sign-in for the API and the hub.** WebSocket connections send the token in the query string, which the server reads only for the hub.
- **Redis backplane.** Turned on by `ConnectionStrings:Redis`, so two or more API servers deliver every message to every page.
- **A Docker Compose stack** with Redis, two API servers, and Nginx with sticky sessions and WebSocket proxying. It runs on Docker and Podman, with health checks on every service.
- **A resilient Angular client.** It refreshes its token before each connection, retries the first connection, and after a reconnect rejoins its conversation and reloads the messages it missed.
- **Integration tests** that start the API in memory and connect real SignalR clients.
- **CI:**
  - a .NET build that treats warnings as errors, then runs the tests
  - an Angular production build
  - a Docker job that starts the whole stack and checks it through Nginx
- **Release workflow.** A `v*` tag publishes the API and client images to GitHub Container Registry and creates the GitHub release.
- Contributor guide, security policy, issue forms and a pull request template.

### Changed

- Upgraded the API to .NET 10 and the solution to the `.slnx` format.
- Upgraded the client from Angular 17 to Angular 22, with the application builder and the built-in control flow (`@if`, `@for`).
- A redesigned chat interface: sign-in, conversation list and chat screens with message bubbles, a members list, a live connection status, and a "typing" label with names.
- Avatars show each user's initials, instead of images loaded from a third-party site.
- After joining a conversation, or after a reconnect, the page reloads the members list as well as the messages, so it shows people who joined meanwhile.
- The chat scrolls to the newest message.
- Bootstrap and Font Awesome are now bundled from npm instead of loaded from CDNs, so the app works without internet access.
- The API image builds from `src/server`, so its Dockerfile has the default name and works with every compose tool, including `podman-compose` on Windows.
- The SQLite migrations are combined into one initial migration.
- StyleCop Analyzers 1.3, with rules that match the code style in `.editorconfig`.

### Fixed

- The client's `package-lock.json` was ignored by Git, so `npm ci` failed on a fresh clone, in CI and in the client image build. It is now committed.
- The navigation bar was hidden, and its brand link pointed to a page that does not exist.
- Unknown addresses now go back to the sign-in page instead of showing a blank page.

### Removed

- The Azure SignalR serverless mode and its Angular page.
- The old `HubService` and notification services, replaced by the typed hub.
- The unused Karma test setup in the client.
- Debug logging and commented-out code.

[Unreleased]: https://github.com/dipjyotisikder/signalr-angular-chat/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/dipjyotisikder/signalr-angular-chat/releases/tag/v1.0.0
