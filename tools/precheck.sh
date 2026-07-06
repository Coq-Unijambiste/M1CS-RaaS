#!/bin/bash
# M1CYBER RaaS - Pre-Attack Checklist
# Verify all prerequisites before launching the attack

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

echo -e "${RED}"
echo "============================================================"
echo "  M1CYBER RaaS - Pre-Attack Checklist"
echo "============================================================"
echo -e "${NC}"

echo -e "${BLUE}[1/5] Network connectivity...${NC}"
if ping -c 1 -W 2 192.168.56.20 > /dev/null 2>&1; then
    echo -e "${GREEN}  [+] Target 192.168.56.20 is reachable${NC}"
else
    echo -e "${RED}  [-] Target NOT reachable!${NC}"
fi

echo -e "${BLUE}[2/5] SMB port (445)...${NC}"
if nmap -p 445 192.168.56.20 2>/dev/null | grep -q "445/tcp open"; then
    echo -e "${GREEN}  [+] SMB port open (propagation enabled)${NC}"
else
    echo -e "${YELLOW}  [!] SMB port closed (propagation unavailable)${NC}"
fi

echo -e "${BLUE}[3/5] Metasploit...${NC}"
which msfconsole > /dev/null 2>&1 && echo -e "${GREEN}  [+] Metasploit installed${NC}" || echo -e "${RED}  [-] Metasploit missing${NC}"

echo -e "${BLUE}[4/5] Mono C# compiler...${NC}"
which mcs > /dev/null 2>&1 && echo -e "${GREEN}  [+] mcs $(mcs --version)${NC}" || echo -e "${RED}  [-] mcs not found${NC}"

echo -e "${BLUE}[5/5] Windows VM prerequisites...${NC}"
echo -e "${YELLOW}  Verify on Windows 10 VM:${NC}"
echo "    [ ] Windows Defender DISABLED"
echo "    [ ] Firewall DISABLED"
echo "    [ ] UAC DISABLED"
echo "    [ ] VM snapshot TAKEN"

echo ""
echo -e "${GREEN}[+] Pre-check complete${NC}"
