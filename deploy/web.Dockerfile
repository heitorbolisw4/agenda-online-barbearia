# Imagem do front + Caddy. O Caddy serve o React, repassa /api para a API
# e pega o certificado HTTPS sozinho (Let's Encrypt).
# Rodar da raiz do repositório: docker build -f deploy/web.Dockerfile .

FROM node:22-alpine AS build
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
# Front e API no mesmo domínio: o navegador chama /api/... e o Caddy repassa. Sem CORS.
ENV VITE_API_URL=/api
RUN npm run build

FROM caddy:2-alpine
COPY deploy/Caddyfile /etc/caddy/Caddyfile
COPY --from=build /web/dist /srv
