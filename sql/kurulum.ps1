param(
    [string]$PgUser = "postgres",
    [string]$PgHost = "localhost",
    [string]$PgPort = "5432"
)
$ErrorActionPreference = "Stop"
$Dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$common = @("-U", $PgUser, "-h", $PgHost, "-p", $PgPort, "-v", "ON_ERROR_STOP=1")

psql @common -d postgres -c "DROP DATABASE IF EXISTS licensevault_db;"
psql @common -d postgres -f "$Dir\1_kurulum\01_veritabani.sql"

$files = @(
    "1_kurulum\02_tablolar.sql",
    "1_kurulum\03_indeks_gorunum_tetikleyici.sql",
    "1_kurulum\04_tablo_degisiklikleri.sql",
    "1_kurulum\05_ornek_veriler.sql",
    "2_normalizasyon\01_normalizasyon_oncesi_tablolar.sql"
)
foreach ($f in $files) {
    Write-Host $f
    psql @common -d licensevault_db -q -f "$Dir\$f"
    if ($LASTEXITCODE -ne 0) { throw "$f çalıştırılamadı." }
}
Write-Host "licensevault_db hazır."
