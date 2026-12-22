#Requires -Version 5.1
<#
.SYNOPSIS
    Instalador do app MAUI (Android) — Minhas Finanças
    Publica o app e instala num tablet/celular conectado por cabo USB.
.DESCRIPTION
    Verifica o adb e o aparelho conectado, publica o app Android em modo
    Release (ou builda e executa em modo Dev, com -Dev) e instala/atualiza
    no dispositivo escolhido.
.PARAMETER Dev
    Em vez de publicar e instalar o .apk via adb, usa "dotnet build -t:Run"
    (builda, instala e já abre o app — mais rápido para testar durante o
    desenvolvimento, mas exige o workload MAUI completo com suporte a Run).
.NOTES
    Pré-requisitos:
      - .NET SDK 9 com o workload "maui" instalado (dotnet workload install maui)
      - Android SDK Platform Tools (adb) — instalado junto com o workload MAUI,
        normalmente em %LOCALAPPDATA%\Android\Sdk\platform-tools
      - No tablet: Opções do desenvolvedor + Depuração USB ativadas
        (Configurações → Sobre o tablet → toque 7x em "Número da versão";
        depois Configurações → Sistema → Opções do desenvolvedor → Depuração USB)
#>

param(
    [switch]$Dev
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# ── Cores ────────────────────────────────────────────────────────────────────
function Write-Step { param($msg) Write-Host "▶ $msg" -ForegroundColor Cyan }
function Write-OK   { param($msg) Write-Host "✓ $msg" -ForegroundColor Green }
function Write-Warn { param($msg) Write-Host "⚠ $msg" -ForegroundColor Yellow }
function Write-Fail { param($msg) Write-Host "✗ $msg" -ForegroundColor Red }

# ── Caminhos ─────────────────────────────────────────────────────────────────
$ScriptDir  = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectDir = Split-Path -Parent $ScriptDir
$MauiDir    = "$ProjectDir\src\MinhasFinancas.Maui"
$TargetFw   = "net9.0-android"

Write-Host ""
Write-Host "════════════════════════════════════════════════════" -ForegroundColor Blue
Write-Host "  Minhas Finanças — Instalar no tablet (Android/USB) " -ForegroundColor Blue
Write-Host "════════════════════════════════════════════════════" -ForegroundColor Blue
Write-Host ""

# ── 1. Pré-requisitos ──────────────────────────────────────────────────────────
Write-Step "Verificando pré-requisitos..."

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Fail "dotnet não encontrado. Instale o .NET 9 SDK:"
    Write-Host "  https://dotnet.microsoft.com/download/dotnet/9.0" -ForegroundColor Yellow
    exit 1
}
Write-OK "dotnet $(dotnet --version) encontrado"

if (-not (Test-Path $MauiDir)) {
    Write-Fail "Projeto MAUI não encontrado em $MauiDir"
    exit 1
}

$workloads = dotnet workload list 2>$null
if (-not ($workloads -match '\bmaui\b' -or $workloads -match '\bmaui-android\b')) {
    Write-Warn "Workload 'maui' não parece estar instalado."
    $resposta = Read-Host "  Instalar agora com 'dotnet workload install maui'? (s/N)"
    if ($resposta -eq 's' -or $resposta -eq 'S') {
        dotnet workload install maui
        if ($LASTEXITCODE -ne 0) { Write-Fail "Falha ao instalar o workload maui"; exit 1 }
    } else {
        Write-Fail "Instale o workload antes de continuar: dotnet workload install maui"
        exit 1
    }
}
Write-OK "Workload MAUI disponível"

# ── 2. Localizar adb ───────────────────────────────────────────────────────────
Write-Step "Localizando adb (Android Debug Bridge)..."

$adb = (Get-Command adb -ErrorAction SilentlyContinue).Source
if (-not $adb) {
    $candidatos = @(
        "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe",
        "$env:ANDROID_HOME\platform-tools\adb.exe",
        "$env:ANDROID_SDK_ROOT\platform-tools\adb.exe",
        "${env:ProgramFiles(x86)}\Android\android-sdk\platform-tools\adb.exe",
        "$env:ProgramFiles\Android\android-sdk\platform-tools\adb.exe"
    )
    $adb = $candidatos | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
}

if (-not $adb) {
    Write-Fail "adb não encontrado. Ele vem com o Android SDK instalado pelo workload MAUI."
    Write-Host "  Local comum: %LOCALAPPDATA%\Android\Sdk\platform-tools\adb.exe" -ForegroundColor Yellow
    Write-Host "  Adicione essa pasta ao PATH ou informe o caminho manualmente." -ForegroundColor Yellow
    exit 1
}
Write-OK "adb encontrado em $adb"

# ── 3. Detectar dispositivo conectado ──────────────────────────────────────────
Write-Step "Procurando tablet/celular conectado por USB..."

& $adb start-server | Out-Null
$saida = & $adb devices
$linhas = $saida | Select-Object -Skip 1 | Where-Object { $_.Trim() -ne '' }

$dispositivos = $linhas | ForEach-Object {
    $partes = $_ -split '\s+'
    [PSCustomObject]@{ Serial = $partes[0]; Estado = $partes[1] }
}

$autorizados    = @($dispositivos | Where-Object { $_.Estado -eq 'device' })
$naoAutorizados = @($dispositivos | Where-Object { $_.Estado -eq 'unauthorized' })

if ($autorizados.Count -eq 0) {
    if ($naoAutorizados.Count -gt 0) {
        Write-Fail "Dispositivo conectado, mas não autorizado."
        Write-Host "  Desbloqueie o tablet e toque em 'Permitir depuração USB' na caixa de diálogo." -ForegroundColor Yellow
    } else {
        Write-Fail "Nenhum dispositivo encontrado."
        Write-Host "  Verifique se:" -ForegroundColor Yellow
        Write-Host "   1. O cabo USB está conectado (use um cabo de dados, não só de carga)." -ForegroundColor Yellow
        Write-Host "   2. A Depuração USB está ativada em Opções do desenvolvedor, no tablet." -ForegroundColor Yellow
        Write-Host "   3. O tablet está desbloqueado (a tela de permissão só aparece desbloqueado)." -ForegroundColor Yellow
    }
    exit 1
}

$dispositivo = $null
if ($autorizados.Count -eq 1) {
    $dispositivo = $autorizados[0]
    Write-OK "Dispositivo encontrado: $($dispositivo.Serial)"
} else {
    Write-Warn "Mais de um dispositivo encontrado:"
    for ($i = 0; $i -lt $autorizados.Count; $i++) {
        Write-Host "   [$i] $($autorizados[$i].Serial)" -ForegroundColor White
    }
    $escolha = Read-Host "  Escolha o número do tablet de destino"
    $dispositivo = $autorizados[[int]$escolha]
}

$serial = $dispositivo.Serial

# ── 4a. Modo Dev — build + run direto ─────────────────────────────────────────
if ($Dev) {
    Write-Step "Compilando, instalando e abrindo o app (modo Dev)..."
    $env:ANDROID_SERIAL = $serial
    Push-Location $MauiDir
    try {
        dotnet build -t:Run -f $TargetFw
        if ($LASTEXITCODE -ne 0) { Write-Fail "Falha ao compilar/instalar em modo Dev"; exit 1 }
    } finally {
        Pop-Location
    }
    Write-OK "App instalado e aberto no dispositivo $serial"
    exit 0
}

# ── 4b. Modo padrão — publicar Release e instalar o .apk via adb ──────────────
Write-Step "Publicando o app em modo Release (pode levar alguns minutos)..."

Push-Location $MauiDir
try {
    dotnet publish -f $TargetFw -c Release -p:AndroidPackageFormat=apk --nologo
    if ($LASTEXITCODE -ne 0) { Write-Fail "Falha ao publicar o app"; exit 1 }
} finally {
    Pop-Location
}
Write-OK "Publicação concluída"

Write-Step "Localizando o .apk gerado..."
$publishDir = "$MauiDir\bin\Release\$TargetFw\publish"
$apk = Get-ChildItem -Path $publishDir -Filter "*-Signed.apk" -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $apk) {
    $apk = Get-ChildItem -Path $publishDir -Filter "*.apk" -ErrorAction SilentlyContinue | Select-Object -First 1
}
if (-not $apk) {
    Write-Fail "Nenhum .apk encontrado em $publishDir"
    exit 1
}
Write-OK "Encontrado: $($apk.Name)"

Write-Step "Instalando no dispositivo $serial..."
& $adb -s $serial install -r "$($apk.FullName)"
if ($LASTEXITCODE -ne 0) {
    Write-Fail "Falha ao instalar o .apk no dispositivo"
    exit 1
}

Write-Host ""
Write-Host "════════════════════════════════════════════════════" -ForegroundColor Green
Write-Host "  App instalado com sucesso no tablet!               " -ForegroundColor Green
Write-Host "════════════════════════════════════════════════════" -ForegroundColor Green
Write-Host ""
Write-Host "  Procure por 'Finanças' na tela de apps do tablet." -ForegroundColor White
Write-Host ""
Write-Host "  Dica: rode com -Dev para compilar, instalar e abrir" -ForegroundColor DarkGray
Write-Host "  o app automaticamente, sem gerar .apk — útil durante" -ForegroundColor DarkGray
Write-Host "  o desenvolvimento." -ForegroundColor DarkGray
Write-Host ""
