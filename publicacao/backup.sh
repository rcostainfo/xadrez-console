#!/bin/bash
# Grava com outro nome e só renomeia no fim, para nunca haver uma cópia pela metade.
while true; do
  arquivo="/backups/xadrez-$(date +%Y%m%d-%H%M%S).dump"
  if pg_dump --format=custom --file="$arquivo.parcial" && mv "$arquivo.parcial" "$arquivo"; then
    echo "Cópia pronta: $arquivo"
    find /backups -name 'xadrez-*.dump' -mtime +13 -delete
  else
    echo "FALHA na cópia de segurança" >&2
    rm -f "$arquivo.parcial"
  fi
  sleep 86400
done
