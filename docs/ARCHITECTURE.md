# Architecture et Flux Réseau — M1CYBER RaaS

## Topologie

```
┌──────────────────────────────────────────────────────────────────┐
│                       KALI LINUX                                  │
│                     192.168.32.130                                │
│                                                                    │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────────────┐   │
│  │ msfvenom     │  │ msfconsole   │  │ HTTP Server :8080    │   │
│  │ (payload)    │  │ (listener)   │  │ (transfert fichiers) │   │
│  └──────┬───────┘  └──────┬───────┘  └──────────┬───────────┘   │
│         │                 │                      │                │
└─────────┼─────────────────┼──────────────────────┼────────────────┘
          │                 │                      │
          │          Host-Only (VMnet1) — 192.168.32.0/24
          │                 │                      │
┌─────────┼─────────────────┼──────────────────────┼────────────────┐
│         ▼                 ▼                      ▼                 │
│                    WINDOWS 10 (192.168.32.140)                     │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │ PHASE 0 : Accès initial                                      │ │
│  │                                                               │ │
│  │ raas_payload.exe ──── reverse_tcp :4444 ────▶ Meterpreter   │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                              │                                     │
│                              ▼                                     │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │ PHASE 1 : Vol d'identifiants (CredentialStealer.exe)        │ │
│  │                                                               │ │
│  │ SAM dump ──▶ C:\Windows\Temp\_stolen_creds_M1CYBER\         │ │
│  │ Chrome/Edge SQLite → URLs + usernames                        │ │
│  │ netsh wlan → WiFi SSID + passwords                           │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                              │                                     │
│                              ▼                                     │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │ PHASE 2 : Chiffrement (Ransomware.exe)                       │ │
│  │                                                               │ │
│  │ AES-256-CBC → *.M1CYBER                                     │ │
│  │ Wallpaper + LISEZ_MOI.txt multi-path                         │ │
│  │ Scan profils + partages réseau + lecteurs                    │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                              │                                     │
│                              ▼                                     │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │ PHASE 3 : Propagation (SMBPropagation.exe)                   │ │
│  │                                                               │ │
│  │ Discovery: ARP + net view + ping sweep 1-254                 │ │
│  │ SMB scan: TCP connect port 445                               │ │
│  │ Lateral: WMI / SchTasks / C$ / Shares / Services / NETLOGON │ │
│  └─────────────────────────────────────────────────────────────┘ │
└───────────────────────────────────────────────────────────────────┘
                              │
                    SMB / WMI / SchTasks
                              │
┌─────────────────────────────▼─────────────────────────────────────┐
│              WINDOWS SERVER 2019 AD (192.168.32.150)               │
│                                                                    │
│  ┌──────────────────────────────────────────────────────────────┐ │
│  │ Vecteur 1 : WMI + C$ copy                                     │ │
│  │   C:\Windows\Temp\_M1CYBER_staging\*.exe                     │ │
│  │   wmic process call create → Launcher.exe                    │ │
│  └──────────────────────────────────────────────────────────────┘ │
│                              │                                      │
│                              ▼                                      │
│  ┌──────────────────────────────────────────────────────────────┐ │
│  │ Exécution : Launcher.exe → Ransomware.exe                    │ │
│  │   Chiffrement des profils utilisateur                         │ │
│  │   LISEZ_MOI.txt sur le Bureau                                 │ │
│  └──────────────────────────────────────────────────────────────┘ │
└────────────────────────────────────────────────────────────────────┘
```

---

## Séquence réseau détaillée

### 1. Accès initial

```
Windows 10                              Kali
    │                                     │
    │  TCP SYN :4444                     │
    │ ─────────────────────────────────▶  │
    │                                     │
    │  Meterpreter session (AES-256)     │
    │ ◀───────────────────────────────── │
    │                                     │
    │  HTTP GET :8080/raas_payload.exe   │
    │ ─────────────────────────────────▶  │
```

### 2. Déploiement

```
Kali                                    Windows 10
    │                                     │
    │  Meterpreter upload *.exe           │
    │ ─────────────────────────────────▶  │ C:\M1CYBER\
    │                                     │
    │  Meterpreter execute Launcher.exe   │
    │ ─────────────────────────────────▶  │
```

### 3. Propagation SMB/WMI

```
Windows 10 (192.168.32.140)              Windows Server (192.168.32.150)
    │                                     │
    │  ARP Request (broadcast)            │
    │ ─────────────────────────────────▶  │
    │                                     │
    │  TCP SYN :445                      │
    │ ─────────────────────────────────▶  │
    │  TCP SYN-ACK :445                  │
    │ ◀─────────────────────────────────  │
    │                                     │
    │  SMB Negotiate + Session Setup     │
    │ ─────────────────────────────────▶  │
    │  (Kerberos/NTLM auth)              │
    │                                     │
    │  SMB TreeConnect \\IP\C$           │
    │ ─────────────────────────────────▶  │
    │                                     │
    │  SMB Write Launcher.exe           │
    │ ─────────────────────────────────▶  │ C:\Windows\Temp\_M1CYBER_staging\
    │                                     │
    │  DCOM WMI Win32_Process.Create()   │
    │ ─────────────────────────────────▶  │
    │  Port 135 (RPC/DCOM)               │
    │                                     │
    │  Launcher.exe → Ransomware.exe     │ (local)
```

---

## Protocoles réseau utilisés

| Protocole | Port | Direction | Usage |
|-----------|------|-----------|-------|
| **Meterpreter (TCP)** | 4444 | Win10 → Kali | Canal C&C chiffré |
| **HTTP** | 8080 | Win10 → Kali | Téléchargement initial payload |
| **SMB (TCP)** | 445 | Win10 → Serveur | Copie fichiers + auth |
| **DCOM/RPC** | 135 | Win10 → Serveur | WMI process creation |
| **SchTasks (RPC)** | 135 | Win10 → Serveur | Création tâche planifiée |
| **ICMP** | - | Win10 → Réseau | ARP / ping sweep discovery |

---

## Vecteurs de propagation (ordre de priorité)

| # | Méthode | Protocole | Accès requis |
|---|---------|-----------|-------------|
| 1 | **WMI + C$** | DCOM/RPC + SMB | Admin |
| 2 | **SchTasks SYSTEM** | RPC + SMB | Admin |
| 3 | **C$ mount** | SMB | Admin |
| 4 | **Writable shares** | SMB | Écriture partage |
| 5 | **Service creation** | RPC (SCM) | Droits SC Manager |
| 6 | **NETLOGON/SYSVOL** | SMB | Écriture scripts |

---

## Logs et artefacts réseau

### Côté Windows 10

```
C:\Windows\Temp\raas_launcher.log          # Log de l'orchestrateur
C:\Windows\Temp\raas_smb_propagation.log   # Log de propagation
C:\Windows\Temp\_log_M1CYBER.json          # Fichiers chiffrés
C:\Windows\Temp\_stolen_creds_M1CYBER\     # Identifiants volés
```

### Côté Windows Server 2019

```
C:\Windows\Temp\_M1CYBER_staging\          # Payloads déployés
C:\Windows\Temp\raas_launcher.log          # Log de l'orchestrateur
C:\Windows\Temp\_log_M1CYBER.json          # Fichiers chiffrés
C:\Users\*\Desktop\LISEZ_MOI.txt           # Note de rançon
```

---

## Flux de données du chiffrement

```
┌──────────┐    ┌──────────────┐    ┌──────────────┐    ┌───────────┐
│ Plaintext│───▶│ RNGCrypto    │───▶│ AES-256-CBC  │───▶│ IV(16) +  │
│ (fichier)│    │ Service      │    │ Encryptor    │    │ Ciphertext│
│          │    │ Provider     │    │ (PKCS7 pad)  │    │           │
└──────────┘    │ → Key(32 B)  │    └──────────────┘    └─────┬─────┘
                │ → IV(16 B)   │                               │
                └──────────────┘                         ┌─────▼──────┐
                                                        │  .M1CYBER  │
                                                        └────────────┘
```

---

## Points de sécurité

### Métriques défensives

- **Extensions** : 60+ types de fichiers ciblés
- **Exclusions** : `C:\Windows`, `C:\Program Files`, `$Recycle.Bin`
- **Clé** : Base64 dans `C:\Windows\Temp\`, non protégée (améliorable → RSA)
- **Canal C&C** : TCP reverse non-TLS (améliorable → reverse_https)

### Améliorations possibles

- Chiffrement de la clé AES par RSA (clé publique hardcodée)
- Communication C&C via HTTPS avec certificat auto-signé
- Exfiltration des données avant chiffrement (double extorsion)
- Persistance via Registry Run / Scheduled Tasks
- Obfuscation .NET (ConfuserEx, .NET Reactor)
- Anti-VM / anti-debug checks
- Délai aléatoire avant exécution (anti-sandbox)

---

## Diagramme de séquence

```
Kali              Win10             WinServer (AD)
 │                  │                    │
 │──payload.exe──▶  │                    │
 │                  │                    │
 │◀───Meterpreter───│                    │
 │                  │                    │
 │──upload exes──▶  │                    │
 │──execute──────▶  │                    │
 │                  │                    │
 │                  │──ARP scan───────▶  │
 │                  │◀──reply──────────  │
 │                  │                    │
 │                  │──SMB 445 SYN────▶  │
 │                  │◀──SYN-ACK────────  │
 │                  │                    │
 │                  │──C$ TreeConnect─▶  │
 │                  │──Write Launcher─▶  │
 │                  │──WMI Create()───▶  │
 │                  │                    │
 │                  │               ┌────▼──────────┐
 │                  │               │ Launcher.exe  │
 │                  │               │ Ransomware.exe│
 │                  │               │ *.M1CYBER     │
 │                  │               └───────────────┘
```

---

<p align="center">M1 Cybersécurité — DIGISEC 2025</p>
