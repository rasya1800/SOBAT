param(
  [string]$ApiUrl = "https://acum-sobat-dev.azurewebsites.net/api/AppConfig/check?platform=ANDROID&package=com.aquaproof.sobat",
  # [string]$ApiUrl = "http://192.168.16.50:5106/api/AppConfig/check?platform=ANDROID&package=com.aquaproof.sobat",
  [string]$PubspecPath = "pubspec.yaml"
)

if (-not (Test-Path -Path $PubspecPath)) {
  throw "File '$PubspecPath' tidak ditemukan."
}

# Ambil versi dari API
$response = Invoke-RestMethod -Uri $ApiUrl -Method GET -Headers @{ Accept = "application/json" }
$latest = $response.latestVersion
$vcode = $response.versioncode
if (-not $latest) { throw "latestVersion not found from API response." }

# (opsional) validasi sederhana semver: 1.2 atau 1.2.3
if ($latest -notmatch '^\d+(\.\d+){1,2}$') {
  Write-Warning "Format latestVersion tidak standar (semver sederhana). Nilai: '$latest'"
}

# Build number unik (timestamp)
$buildNum = (Get-Date -Format "yyMMddHHmm")

# Backup pubspec.yaml
Copy-Item -Path $PubspecPath -Destination "$PubspecPath.bak" -Force

# Baca & hapus SEMUA baris version: yang ada, lalu tulis ulang di atas
$pubspec = Get-Content -Raw -Path $PubspecPath

# Hapus baris 'version: ...' (jika ada lebih dari satu sekalipun)
$pubspecNoVersion = [regex]::Replace($pubspec, '^\s*version\s*:\s*.+\r?\n?', '', 'Multiline')

# Rapikan newline awal yang berlebih
$pubspecNoVersion = $pubspecNoVersion.TrimStart("`r","`n")

# Susun konten baru dengan version di paling atas
$newContent = "version: $latest+$vcode`r`n$pubspecNoVersion"

# Tulis kembali
Set-Content -Path $PubspecPath -Value $newContent -Encoding UTF8

Write-Host "OK: pubspec.yaml diset ke version: $latest+$vcode"
