#!/bin/bash
# M1CYBER RaaS - Build Script
# Compiles all C# source files into Windows PE32 executables
# Requires: mono-mcs (Mono C# Compiler)

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SRC_DIR="$SCRIPT_DIR/../src"
BUILD_DIR="$SCRIPT_DIR/../build"

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m'

echo -e "${RED}"
echo "============================================================"
echo "  M1CYBER RaaS - Build Tool"
echo "  Compiles C# sources to Windows .exe"
echo "============================================================"
echo -e "${NC}"

if ! which mcs > /dev/null 2>&1; then
    echo -e "${RED}[-] Mono C# compiler (mcs) not found!${NC}"
    echo -e "${YELLOW}    Install: sudo apt install mono-mcs${NC}"
    exit 1
fi

mkdir -p "$BUILD_DIR"

echo -e "${GREEN}[+] Compiler: $(mcs --version)${NC}"
echo ""

compile() {
    local src="$1"
    local name="${src%.cs}"
    local extra="$2"

    echo -e "${YELLOW}  Building $name.exe...${NC}"

    if [ -n "$extra" ]; then
        mcs -target:exe -out:"$BUILD_DIR/$name.exe" "$SRC_DIR/$src" $extra 2>&1
    else
        mcs -target:exe -out:"$BUILD_DIR/$name.exe" "$SRC_DIR/$src" 2>&1
    fi

    if [ $? -eq 0 ]; then
        SIZE=$(ls -lh "$BUILD_DIR/$name.exe" | awk '{print $5}')
        echo -e "${GREEN}    [+] $name.exe ($SIZE) - PE32 Windows executable${NC}"
    else
        echo -e "${RED}    [-] Failed${NC}"
        exit 1
    fi
}

compile "Ransomware.cs" "-r:System.Drawing"
compile "CredentialStealer.cs"
compile "Decryptor.cs"
compile "Launcher.cs"
compile "SMBPropagation.cs"

echo ""
echo -e "${GREEN}============================================================${NC}"
echo -e "${GREEN}  Build complete!${NC}"
echo -e "${GREEN}  Output: $BUILD_DIR/${NC}"
echo -e "${GREEN}============================================================${NC}"
ls -lh "$BUILD_DIR"/*.exe 2>/dev/null
