#!/usr/bin/env bash
# Backup do banco de produção. Feito para rodar no cron, todo dia.
#   - gera um dump em ~/backups (formato custom do pg_dump: compacto e restaura com pg_restore)
#   - apaga os dumps com mais de BACKUP_DIAS dias
#   - se RCLONE_DESTINO estiver definido, copia o dump para fora da VPS (ex.: gdrive:agenda-backups)
set -euo pipefail
umask 077                                        # dump tem nome e telefone de cliente: só o dono lê

cd "$(dirname "$0")/.."                          # raiz do repositório, de onde quer que o cron chame
COMPOSE=(docker compose -f deploy/compose.prod.yaml --env-file deploy/.env)
PASTA="${BACKUP_DIR:-$HOME/backups}"
DIAS="${BACKUP_DIAS:-14}"

mkdir -p "$PASTA"
chmod 700 "$PASTA"
ARQUIVO="$PASTA/agenda-$(date +%F-%H%M).dump"

# Grava em .tmp e só renomeia no fim: um dump pela metade nunca parece um backup válido.
"${COMPOSE[@]}" exec -T db pg_dump -U agenda -Fc agenda > "$ARQUIVO.tmp"
mv "$ARQUIVO.tmp" "$ARQUIVO"
echo "$(date '+%F %T') backup ok: $ARQUIVO ($(du -h "$ARQUIVO" | cut -f1))"

find "$PASTA" -name 'agenda-*.dump' -mtime +"$DIAS" -delete

if [ -n "${RCLONE_DESTINO:-}" ]; then
  rclone copy "$ARQUIVO" "$RCLONE_DESTINO"
  echo "$(date '+%F %T') copiado para $RCLONE_DESTINO"
fi
