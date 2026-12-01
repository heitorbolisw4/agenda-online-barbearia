# Deploy (VPS)

Tudo roda em Docker: **Postgres**, **API** e **Caddy** (serve o front e cuida do HTTPS).
Só o Caddy fica exposto na internet (portas 80 e 443).

```
navegador ──HTTPS──> Caddy ──/api/*──> API ──> Postgres
                       └──── resto ───> front React (arquivos estáticos)
```

## Antes da primeira subida

1. **Domínio:** crie um registro `A` apontando para o IP da VPS. Espere propagar (`ping seu.dominio`).
2. **Docker** na VPS (Debian): siga a doc oficial "Install Docker Engine on Debian", pelo repositório da Docker (o `docker.io` do apt do Debian vem sem o `docker compose` novo).
3. **Firewall:** libere só 22, 80 e 443. No Debian: `apt install ufw`, `ufw allow 22,80,443/tcp`, `ufw enable`. Cuidado: o Docker publica porta por fora do ufw, por isso o compose só publica 80 e 443.
4. **Segredos:** `cp deploy/.env.example deploy/.env` e preencha. Esse arquivo nunca vai para o Git.

## Subir e atualizar

```bash
git pull
docker compose -f deploy/compose.prod.yaml --env-file deploy/.env up -d --build
```

Na subida a API aplica as migrações sozinha. Na primeira vez ela também cria o proprietário do `.env`.
Depois de entrar com ele, apague as linhas `PROPRIETARIO_*` do `.env`.

Ver os logs: `docker compose -f deploy/compose.prod.yaml logs -f api`

## Backup

Dump diário, guardado **fora da VPS**. Se a VPS morrer, o backup não pode morrer junto.

```bash
docker compose -f deploy/compose.prod.yaml exec -T db pg_dump -U agenda -Fc agenda > agenda-$(date +%F).dump
```

Restaurar (teste isso pelo menos uma vez):

```bash
docker compose -f deploy/compose.prod.yaml exec -T db pg_restore -U agenda -d agenda --clean < agenda-AAAA-MM-DD.dump
```
