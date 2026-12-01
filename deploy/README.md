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

O `deploy/backup.sh` gera um dump do banco em `~/backups`, guarda os últimos 14 dias e, se configurado, copia para fora da VPS.
**Fora da VPS é o que importa:** se a VPS morrer ou for reinstalada, o que está nela morre junto.

### 1. Testar na mão

```bash
cd ~/agenda && ./deploy/backup.sh
ls -l ~/backups
```

### 2. Agendar todo dia às 3h

`crontab -e` e adicione a linha:

```
0 3 * * * $HOME/agenda/deploy/backup.sh >> $HOME/backups/backup.log 2>&1
```

### 3. Copiar para o Google Drive (rclone)

1. Na VPS: `sudo apt install -y rclone`.
2. `rclone config` → `n` (novo) → nome `gdrive` → tipo `drive` → deixe o resto no padrão.
   Quando perguntar "Use web browser to automatically authenticate?", responda **n**: a VPS não tem navegador.
3. O rclone mostra um comando `rclone authorize "drive" ...`. Rode esse comando no **seu PC**
   (baixe o rclone para Windows em rclone.org/downloads), faça login no Google e cole o token de volta na VPS.
4. Teste: `rclone mkdir gdrive:agenda-backups && rclone ls gdrive:agenda-backups`.
5. No cron, defina o destino antes do script:

```
0 3 * * * RCLONE_DESTINO=gdrive:agenda-backups $HOME/agenda/deploy/backup.sh >> $HOME/backups/backup.log 2>&1
```

### Restaurar

Teste pelo menos uma vez. Backup que nunca foi restaurado é só esperança.

```bash
cd ~/agenda
docker compose -f deploy/compose.prod.yaml --env-file deploy/.env exec -T db \
  pg_restore -U agenda -d agenda --clean --if-exists < ~/backups/agenda-AAAA-MM-DD-HHMM.dump
```
