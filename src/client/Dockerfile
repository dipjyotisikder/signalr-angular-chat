# BUILD STAGE
FROM node:24-alpine AS builder

WORKDIR /app

# Install first, so this layer stays cached until the package files change.
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund --loglevel error

COPY . .
RUN npm run build -- --configuration production

# RUNTIME STAGE
FROM nginx:stable-alpine

# Serves the app, and proxies the API and the SignalR hub to the API servers.
# The image turns templates into config at start, filling in the DNS resolver.
ENV NGINX_ENTRYPOINT_LOCAL_RESOLVERS=1
COPY nginx.conf /etc/nginx/templates/default.conf.template
COPY --from=builder /app/dist/signal-r.client/browser /usr/share/nginx/html

EXPOSE 80
