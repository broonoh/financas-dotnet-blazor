#!/bin/bash
# ============================================================
# Instalar o app MAUI (Android) num tablet/celular conectado
# por cabo USB — Minhas Financas
#
# Uso:
#   ./instalar-tablet.sh         # publica em Release e instala o .apk via adb
#   ./instalar-tablet.sh --dev   # compila, instala e já abre o app (dotnet run)
# ============================================================
set -e

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_DIR="$(dirname "$SCRIPT_DIR")"
MAUI_DIR="$PROJECT_DIR/src/MinhasFinancas.Maui"
TARGET_FW="net9.0-android"
MODO_DEV=false
[ "$1" = "--dev" ] && MODO_DEV=true

GREEN='\033[0;32m'
BLUE='\033[0;34m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m'

log()  { echo -e "${BLUE}▶${NC} $1"; }
ok()   { echo -e "${GREEN}✓${NC} $1"; }
warn() { echo -e "${YELLOW}⚠${NC} $1"; }
fail() { echo -e "${RED}✗${NC} $1"; }

echo ""
echo -e "${BLUE}════════════════════════════════════════════════════${NC}"
echo -e "${BLUE}  Minhas Finanças — Instalar no tablet (Android/USB) ${NC}"
echo -e "${BLUE}════════════════════════════════════════════════════${NC}"
echo ""

# ── 1. Pré-requisitos ────────────────────────────────────────
log "Verificando pré-requisitos..."

command -v dotnet >/dev/null || { fail "dotnet não encontrado. Instale o .NET 9 SDK."; exit 1; }
ok "dotnet $(dotnet --version) encontrado"

if [ ! -d "$MAUI_DIR" ]; then
    fail "Projeto MAUI não encontrado em $MAUI_DIR"
    exit 1
fi

# No Linux só o Android é suportado pelo MAUI (sem iOS/Mac Catalyst), então o
# workload certo é "maui-android" — instalar "maui" aqui costuma falhar por
# tentar puxar os workloads de iOS/Mac, que não existem para Linux.
WORKLOADS="$(dotnet workload list 2>/dev/null || true)"
if ! echo "$WORKLOADS" | grep -qE 'maui-android|^maui\b'; then
    warn "Workload Android do MAUI não parece estar instalado."
    read -rp "  Instalar agora com 'dotnet workload install maui-android android'? (s/N) " resposta
    if [[ "$resposta" =~ ^[sS]$ ]]; then
        dotnet workload install maui-android android
    else
        fail "Instale antes de continuar: dotnet workload install maui-android android"
        exit 1
    fi
fi
ok "Workload Android do MAUI disponível"

# ── 2. Localizar adb ──────────────────────────────────────────
log "Localizando adb (Android Debug Bridge)..."

ADB="$(command -v adb || true)"
if [ -z "$ADB" ]; then
    for candidato in \
        "$HOME/Android/Sdk/platform-tools/adb" \
        "$HOME/.android/sdk/platform-tools/adb" \
        "$HOME/android-sdk/platform-tools/adb"
    do
        if [ -x "$candidato" ]; then ADB="$candidato"; break; fi
    done
fi

if [ -z "$ADB" ]; then
    fail "adb não encontrado."
    echo "  Instale com: sudo apt install android-sdk-platform-tools-common android-tools-adb" >&2
    echo "  (isso também configura as regras udev para reconhecer o aparelho)" >&2
    exit 1
fi
ok "adb encontrado em $ADB"

# ── 3. Detectar dispositivo conectado ─────────────────────────
log "Procurando tablet/celular conectado por USB..."

"$ADB" start-server >/dev/null 2>&1 || true
SAIDA="$("$ADB" devices)"
LINHAS="$(echo "$SAIDA" | tail -n +2 | sed '/^\s*$/d')"

AUTORIZADOS=()
NAO_AUTORIZADOS=()
while IFS=$'\t ' read -r serial estado; do
    [ -z "$serial" ] && continue
    case "$estado" in
        device)       AUTORIZADOS+=("$serial") ;;
        unauthorized) NAO_AUTORIZADOS+=("$serial") ;;
    esac
done <<< "$LINHAS"

if [ "${#AUTORIZADOS[@]}" -eq 0 ]; then
    if [ "${#NAO_AUTORIZADOS[@]}" -gt 0 ]; then
        fail "Dispositivo conectado, mas não autorizado."
        echo "  Desbloqueie o tablet e toque em 'Permitir depuração USB' na caixa de diálogo." >&2
    else
        fail "Nenhum dispositivo encontrado."
        echo "  Verifique se:" >&2
        echo "   1. O cabo USB está conectado (use um cabo de dados, não só de carga)." >&2
        echo "   2. A Depuração USB está ativada em Opções do desenvolvedor, no tablet." >&2
        echo "   3. O tablet está desbloqueado (a tela de permissão só aparece desbloqueado)." >&2
        echo "" >&2
        echo "  Se o aparelho aparecer como 'no permissions' em '$ADB devices', faltam" >&2
        echo "  regras udev — instale android-sdk-platform-tools-common e reconecte o cabo." >&2
    fi
    exit 1
fi

SERIAL="${AUTORIZADOS[0]}"
if [ "${#AUTORIZADOS[@]}" -gt 1 ]; then
    warn "Mais de um dispositivo encontrado:"
    for i in "${!AUTORIZADOS[@]}"; do
        echo "   [$i] ${AUTORIZADOS[$i]}"
    done
    read -rp "  Escolha o número do tablet de destino: " escolha
    SERIAL="${AUTORIZADOS[$escolha]}"
fi
ok "Dispositivo selecionado: $SERIAL"

# ── 4a. Modo Dev — build + run direto ─────────────────────────
if $MODO_DEV; then
    log "Compilando, instalando e abrindo o app (modo Dev)..."
    export ANDROID_SERIAL="$SERIAL"
    (cd "$MAUI_DIR" && dotnet build -t:Run -f "$TARGET_FW")
    ok "App instalado e aberto no dispositivo $SERIAL"
    exit 0
fi

# ── 4b. Modo padrão — publicar Release e instalar o .apk ──────
log "Publicando o app em modo Release (pode levar alguns minutos)..."
(cd "$MAUI_DIR" && dotnet publish -f "$TARGET_FW" -c Release -p:AndroidPackageFormat=apk)
ok "Publicação concluída"

log "Localizando o .apk gerado..."
PUBLISH_DIR="$MAUI_DIR/bin/Release/$TARGET_FW/publish"
APK="$(find "$PUBLISH_DIR" -maxdepth 1 -name '*-Signed.apk' | head -n1)"
[ -z "$APK" ] && APK="$(find "$PUBLISH_DIR" -maxdepth 1 -name '*.apk' | head -n1)"

if [ -z "$APK" ]; then
    fail "Nenhum .apk encontrado em $PUBLISH_DIR"
    exit 1
fi
ok "Encontrado: $(basename "$APK")"

log "Instalando no dispositivo $SERIAL..."
"$ADB" -s "$SERIAL" install -r "$APK"

echo ""
echo -e "${GREEN}════════════════════════════════════════════════════${NC}"
echo -e "${GREEN}  App instalado com sucesso no tablet!               ${NC}"
echo -e "${GREEN}════════════════════════════════════════════════════${NC}"
echo ""
echo "  Procure por 'Finanças' na tela de apps do tablet."
echo ""
echo "  Dica: rode com --dev para compilar, instalar e abrir"
echo "  o app automaticamente, sem gerar .apk — útil durante"
echo "  o desenvolvimento."
echo ""
