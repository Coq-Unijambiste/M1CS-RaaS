#!/bin/bash
# M1CYBER RaaS - Quick Test
# Verifies all build artifacts and connectivity

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BUILD_DIR="$SCRIPT_DIR/../build"

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

echo -e "${RED}"
echo "============================================================"
echo "  M1CYBER RaaS - Quick Test"
echo "============================================================"
echo -e "${NC}"

FAILS=0
EXES=("Ransomware.exe" "CredentialStealer.exe" "Decryptor.exe" "Launcher.exe" "SMBPropagation.exe")

for exe in "${EXES[@]}"; do
    if [ -f "$BUILD_DIR/$exe" ]; then
        TYPE=$(file "$BUILD_DIR/$exe" 2>/dev/null | grep -o "PE32")
        if [ "$TYPE" = "PE32" ]; then
            echo -e "${GREEN}  [+] $exe - Valid PE32${NC}"
        else
            echo -e "${RED}  [-] $exe - Invalid${NC}"
            FAILS=$((FAILS+1))
        fi
    else
        echo -e "${RED}  [-] $exe - Not found${NC}"
        FAILS=$((FAILS+1))
    fi
done

echo ""
if ping -c 1 -W 2 192.168.56.20 > /dev/null 2>&1; then
    echo -e "${GREEN}  [+] Target 192.168.56.20 reachable${NC}"
else
    echo -e "${RED}  [-] Target unreachable${NC}"
    FAILS=$((FAILS+1))
fi

echo ""
if [ $FAILS -eq 0 ]; then
    echo -e "${GREEN}[+] All checks passed!${NC}"
else
    echo -e "${RED}[-] $FAILS check(s) failed${NC}"
fi
