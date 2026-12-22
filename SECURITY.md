# Security policy

## Reporting a problem

If you find a security issue, report it privately:

- Use GitHub's private reporting: [Report a vulnerability](https://github.com/dipjyotisikder/signalr-angular-chat/security/advisories/new). Only you and the maintainer can see it.
- If you can't use GitHub, contact the maintainer through https://dipjyotisikder.com.

Please don't open a public issue for a security problem.

You can expect a reply within a few days. Once a fix is released, it's noted in the [changelog](CHANGELOG.md).

## What this project protects

- **Every API call and hub connection needs a valid token.** Tokens are signed with `Jwt:SecretKey`, checked for issuer, audience and expiry, and allowed no clock skew.
- **Group membership is checked.** The hub adds a connection to a conversation's group only after it checks that the user is a member. A non-member can't join, receive, or send typing events.
- **Tokens in the query string are read only for the hub.** Browsers can't add headers to a WebSocket, so the server accepts `access_token` from the query string on `/signalR` paths only.

## Before you deploy it

This is a reference app. Sign-in takes only a name, so add a real identity provider before real users touch it. Also:

- **Replace `Jwt:SecretKey`** with your own secret of at least 32 characters, for example through the `Jwt__SecretKey` environment variable. The keys in `appsettings.json` and `docker-compose.yml` are public.
- **Set `ASPNETCORE_ENVIRONMENT` to `Production`**, which turns off Swagger.
- **Serve it over HTTPS**, and set `AppConfiguration:AllowedOrigins` to your own site.
- **Secure Redis** with a password and a private network if you use the backplane.

## Supported versions

The latest release gets security fixes.
