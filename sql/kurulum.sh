#!/usr/bin/env bash
set -euo pipefail

DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PGUSER="${PGUSER:-postgres}"
PGHOST="${PGHOST:-localhost}"
PGPORT="${PGPORT:-5432}"
export PGUSER PGHOST PGPORT

psql -d postgres -v ON_ERROR_STOP=1 -c "DROP DATABASE IF EXISTS licensevault_db;"
psql -d postgres -v ON_ERROR_STOP=1 -f "$DIR/1_kurulum/01_veritabani.sql"

for f in \
  1_kurulum/02_tablolar.sql \
  1_kurulum/03_indeks_gorunum_tetikleyici.sql \
  1_kurulum/04_tablo_degisiklikleri.sql \
  1_kurulum/05_ornek_veriler.sql \
  2_normalizasyon/01_normalizasyon_oncesi_tablolar.sql
do
  echo "$f"
  psql -d licensevault_db -v ON_ERROR_STOP=1 -q -f "$DIR/$f"
done

echo "licensevault_db hazır."
