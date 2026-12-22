#!/usr/bin/env bash
# Gera um pacote standalone da versão Desktop (self-contained, single-file),
# pronto para enviar para outra pessoa/máquina sem precisar instalar o .NET.
#
# Uso: ./release.sh [RID] [API_URL]
#   RID      linux-x64 (padrão) | win-x64 | osx-x64 | osx-arm64
#   API_URL  URL da API que o app vai usar (padrão: http://localhost:5000/)
set -e
cd "$(dirname "$0")"

RID="${1:-linux-x64}"
API_URL="${2:-http://localhost:5000/}"

OUT_DIR="release/$RID"
rm -rf "$OUT_DIR"

dotnet publish MinhasFinancas.Desktop.csproj -c Release -r "$RID" \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o "$OUT_DIR"

rm -f "$OUT_DIR"/*.pdb

if [[ "$RID" == win-* ]]; then
    cat > "$OUT_DIR/Iniciar.bat" <<EOF
@echo off
set MINHASFINANCAS_API_URL=$API_URL
start "" "%~dp0MinhasFinancas.Desktop.exe"
EOF
else
    cat > "$OUT_DIR/instalar.sh" <<'INSTALL_EOF'
#!/usr/bin/env bash
set -e
cd "$(dirname "$0")"
chmod +x MinhasFinancas.Desktop executar.sh

if [[ "$OSTYPE" == linux* ]] && ! ldconfig -p | grep -q "libwebkit2gtk-4\.1\|libwebkit2gtk-4\.0"; then
    echo "Aviso: não encontrei o WebKitGTK instalado, necessário para abrir a janela do app."
    echo "Instale com:"
    echo "  Fedora:        sudo dnf install webkit2gtk4.1"
    echo "  Ubuntu/Debian: sudo apt install libwebkit2gtk-4.1-0"
fi

echo "Instalação concluída. Para abrir o app, rode:"
echo "  ./executar.sh"
INSTALL_EOF
    chmod +x "$OUT_DIR/instalar.sh"

    cat > "$OUT_DIR/executar.sh" <<EOF
#!/usr/bin/env bash
cd "\$(dirname "\$0")"
export MINHASFINANCAS_API_URL="$API_URL"
./MinhasFinancas.Desktop
EOF
    chmod +x "$OUT_DIR/executar.sh"
fi

mkdir -p release
ZIP_NAME="MinhasFinancas-Desktop-$RID.zip"
rm -f "release/$ZIP_NAME"
(cd "$OUT_DIR" && zip -rq "../$ZIP_NAME" .)

echo ""
echo "Pacote gerado em: release/$ZIP_NAME ($(du -h "release/$ZIP_NAME" | cut -f1))"
echo ""
echo "Para instalar na outra máquina:"
if [[ "$RID" == win-* ]]; then
    echo "  1. Extrair o zip"
    echo "  2. Clicar duas vezes em Iniciar.bat"
else
    echo "  1. Extrair o zip"
    echo "  2. Rodar ./instalar.sh uma vez"
    echo "  3. Rodar ./executar.sh para abrir o app"
fi
echo ""
echo "O app vai conectar na API em: $API_URL"
echo "Se a outra pessoa não estiver na mesma rede, essa API precisa estar acessível para ela"
echo "(IP da rede local em vez de localhost, ou um servidor publicado)."
