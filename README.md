# Synaptics Trojan / Worm — Reverse Engineering Analysis & Automated Remediation Suite

[English](README.md) | [한국어 (Korean)](README_KR.md)

A reverse engineering analysis and automated PowerShell remediation framework for the **Synaptics Backdoor Trojan / USB Worm** malware family (`Synaptics.exe`).

---

## Threat Overview & Technical Hashes

| Artifact Name          | Role / Classification  | SHA-256 Hash                                                       | MD5 Hash                           | Subsystem / Compiler |
| :--------------------- | :--------------------- | :----------------------------------------------------------------- | :--------------------------------- | :------------------- |
| **`Synaptics.exe`**    | Installed Core Payload | `A3111567E024574FC8AF66CC07038318DEC33573D424CD42ED405317FF1B0C3E` | `2202355FD6995D490D740B649D0F39B6` | Delphi 32-bit PE     |
| **`0321.exe`**         | Delphi Binder / Dropper | `CE56F53E16D8CEC445AC2CF61EAA1E607D85C2EA8994B1CD6C6F7E9BDE0C029B` | `A5500A1FBD5F913ADCF8C434E7233C4D` | Delphi 32-bit PE     |
| **`._cache_0321.exe`** | Extracted Resource Payload (Eternal Return Mod) | `484B217B062D46B46DDEDE004715ADC1E71BB0591D0B0E961CB7747253B7D639` | `40AB66E2F7F0581B8C4554473222CC05` | UPX Packed PE        |

---

## Indicators of Compromise (IoCs)

### Network Indicators

| Type       | Value                                                                                          | Description                                   |
| :--------- | :--------------------------------------------------------------------------------------------- | :-------------------------------------------- |
| **Domain** | `xred.mooo.com`                                                                                | Primary Command & Control (C2) server         |
| **Port**   | `1199`                                                                                         | C2 Communication Port (TCP)                   |
| **URL**    | `http://freedns.afraid.org/api/?action=getdyndns&sha=a30fa98efc092684e8d1c5cff797bcc613562978` | Dynamic DNS resolution API                    |
| **URL**    | `https://www.dropbox.com/s/zhp1b06imehwylq/Synaptics.rar?dl=1`                                 | Secondary payload download                    |
| **URL**    | `http://xred.site50.net/syn/Synaptics.rar`                                                     | Secondary payload download                    |
| **URL**    | `https://docs.google.com/uc?id=...&export=download`                                            | Google Drive payload downloads (Multiple IDs) |

### Exfiltration Accounts (Hardcoded)

- **SMTP User:** `xredline2@gmail.com`
- **SMTP Password:** `xredline2!!x_xr`
- **Data Drop Email:** `xredline1@gmail.com`

### Host Artifacts

- **Registry Run Key:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` -> `Synaptics Pointing Device Driver`
- **Registry Run Key:** `HKLM\Software\Microsoft\Windows\CurrentVersion\Run` -> `Synaptics Pointing Device Driver`
- **Malware Path:** `C:\ProgramData\Synaptics\Synaptics.exe`
- **USB Infection:** Creates `autorun.inf` and hidden `Synaptics.exe` at the root of removable drives.

---

## Threat Intelligence & Ecosystem Context

According to security research by **WatchGuard Threat Lab**, the **XRed Backdoor** (the core engine of `Synaptics.exe`) serves as a primary access and payload delivery mechanism for several prominent threat groups and ransomware strains, including **Anonymous Ransomware**, **AzzaSec**, **BlackSkull**, and **GhosHacker**.

### Kill Chain Integration:

1. **Initial Access & Persistence:** XRed infiltrates the system, establishes registry persistence (`Synaptics Pointing Device Driver`), and starts keyboard hooking.
2. **C2 & Botnet Operations:** Maintains persistent communication with `xred.mooo.com` via TCP port 1199.
3. **Payload Delivery (Ransomware Dropper):** Operates as a secondary downloader fetching encrypted archives (e.g., `Synaptics.rar`) from external services (Dropbox, Google Drive) to deliver final-stage ransomware or destructive tools.

_Reference: [WatchGuard Ransomware Tracker — Anonymous Ransomware](https://www.watchguard.com/wgrd-security-hub/ransomware-tracker/anonymous)_

---

## Reverse Engineering & Execution Architecture

Decompiled pseudocode analysis using **IDA Pro** reveals the following multi-stage execution workflow, starting from the execution of the initial dropper (`0321.exe`) through to the deployment and operation of the core payload (`Synaptics.exe`):

```mermaid
graph TD
    A[User Executes: 0321.exe] -->|sub_477AD8: Resource Extraction| B1[Drop Decoy: ._cache_0321.exe]
    A -->|sub_498B40: Stealth Install| B2[Drop Target: C:\ProgramData\Synaptics\Synaptics.exe]
    
    B1 -->|Launch & Hide| C1[Eternal Return Trainer Payload]
    
    B2 -->|sub_47423C: Mutex Guard| C2[Win32 Mutex: Synaptics2X]
    C2 -->|sub_47357C: Registry Persistence| D[Run Keys & Winlogon Hijacking]
    C2 -->|sub_498F04: Config Engine| E[Load Hardcoded C2 & Exfiltration INI Settings]
    
    E -->|xred.mooo.com:1199| F[Backdoor C2 Connection]
    E -->|sub_458F6C: Keyboard Hook| G[Keylogger & Exfiltration via Gmail SMTP]
    E -->|sub_4975D8: USB Worm Engine| H[autorun.inf & Hidden Exe Propagation]
    E -->|UpdateResourceA: PE Infector| I[File Infector Module: Modify Target EXEs]
```

### Decompiled Code Analysis & Subsystem Breakdown

#### 1. Initial Dropper Execution & Decoy Extraction (`0321.exe` -> `sub_477AD8`)

- **Resource Extraction (`sub_477AD8`)**: When `0321.exe` is executed, `sub_477AD8` queries internal `RT_RCDATA` resources via `FindResourceA`. It appends the prefix `._cache_` to its own filename to construct `._cache_0321.exe`, extracts the embedded UPX-packed decoy payload (Eternal Return game trainer) to disk, applies hidden system attributes (`0x6`), launches `._cache_0321.exe` as a decoy foreground application, and installs `Synaptics.exe`.

#### 2. Stealth Installation & Working Directory Initialization (`sub_498B40`, `sub_498998`)

- **Directory Creation & Attributes (`sub_498B40`)**: Verifies if the active working directory matches `C:\ProgramData\Synaptics`. If executed from another path, it creates `C:\ProgramData\Synaptics`, copies `Synaptics.exe` there, and applies hidden system attributes (`FILE_ATTRIBUTE_HIDDEN | FILE_ATTRIBUTE_SYSTEM` - `0x6`).
- **Background Execution (`sub_498998`)**: Spawns the newly dropped `Synaptics.exe` process via `CreateProcessA` and immediately terminates the foreground installer window via `Forms::TApplication::Terminate()`.

#### 3. Anti-Multi Instance Mutex Guard (`sub_47423C`)

- **Mutex Initialization**: Attempts to create a global Win32 Mutex named `"Synaptics2X"`.
- **Execution Termination**: If `GetLastError()` returns `183` (`ERROR_ALREADY_EXISTS`), `sub_47423C` returns `true`, triggering instant process termination to prevent multiple active instances from drawing user suspicion.

#### 4. Registry Persistence Mechanisms (`sub_47357C`)

- **Run Key Modification**: Uses Delphi's `TRegistry` class to set root keys `0x80000002` (`HKLM`) and `0x80000001` (`HKCU`) under the key `Software\Microsoft\Windows\CurrentVersion\Run`.
- **Masquerading**: Writes value entries under the legitimate-sounding name `Synaptics Pointing Device Driver`.
- **Winlogon Hijacking**: Appends file paths to `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon` (`Userinit` and `Shell` entries).

#### 5. Configuration Engine & Command & Control (`sub_498F04`, `sub_495930`)

- **Hardcoded INI Configuration (`sub_498F04`)**: Loads internal C2 addresses (`xred.mooo.com:1199`), dynamic DNS lookup APIs (`freedns.afraid.org`), and fallback download URLs (`Dropbox`, `Google Drive`).
- **SMTP Exfiltration Credentials**: Uses embedded Gmail credentials (`xredline2@gmail.com` / `xredline2!!x_xr`) to transmit stolen keystrokes and system information to `xredline1@gmail.com`.

#### 6. Keyboard Hooking & Keylogger Module (`sub_458F6C`)

- **System Hooking**: Invokes `SetWindowsHookExA` to install a low-level keyboard hook (`WH_KEYBOARD` / `WH_KEYBOARD_LL`), logging user inputs across active windows.

#### 7. Removable Storage Worm Engine (`sub_4975D8`)

- **Drive Enumeration**: Iterates through all available logical drive letters (`C:` to `Z:`) using `GetLogicalDrives()` and `GetDriveTypeA()`.
- **Autorun Injection**: When `DRIVE_REMOVABLE` or `DRIVE_FIXED` volumes are detected, copies `Synaptics.exe` to the drive root, creates an `autorun.inf` file pointing to the executable, and assigns `Hidden + System` attributes.

#### 8. PE File Infector Module (`UpdateResourceA` / `BeginUpdateResourceA`)

- **Resource Modification**: Uses Windows Resource APIs (`BeginUpdateResourceA`, `UpdateResourceA`, `EndUpdateResourceA`) to inject malicious resources and code into target `.exe` binaries across host storage.

---

## Automated Remediation Script (`remove_synaptics_malware.ps1`)

The repository includes a comprehensive 9-stage PowerShell remediation and immunization script designed to neutralize active infections and prevent re-infection.

### 9-Stage Remediation Architecture

1. **Process Termination**: Identifies and forcefully terminates active processes matching `Synaptics.exe`, `0321.exe`, or `._cache_0321.exe`.
2. **FileSystem Cleanup**: Deletes `C:\ProgramData\Synaptics`, `C:\Users\All Users\Synaptics`, and associated SSL DLLs (`libeay32.dll`, `ssleay32.dll`, `SSLLibrary.ddl`). Employs `takeown` and `icacls` permission overrides if files are locked.
3. **USB & Removable Media Disinfection**: Scans drive letters `C:` through `Z:`, removing malicious `autorun.inf` and `._cache_0321.exe` instances.
4. **System & Temp Folder Deep Scan**: Recursively purges matching malware artifacts across `%TEMP%`, `C:\Windows\Temp`, `%LOCALAPPDATA%`, and `%APPDATA%`.
5. **Registry Persistence Erasure**: Removes malicious values from `HKLM`, `HKCU`, and all loaded user hives (`HKU\S-1-5-21-*\...\Run`). Restores default Windows `Winlogon` (`Userinit` and `Shell`) key paths.
6. **Scheduled Tasks & Services Removal**: Unregisters persistence tasks and stops/removes malicious Windows services.
7. **Startup Cleanup & DNS Flush**: Removes startup shortcuts and executes `Clear-DnsClientCache` to purge cached C2 domain resolutions.
8. **Vaccination & Directory Immunization**:
   - Creates directory `C:\ProgramData\Synaptics` and applies explicit Access Control List (ACL) `Deny` rules (`Write`, `Delete`, `CreateFiles`) for `Everyone`.
   - Creates read-only dummy `autorun.inf` directories on non-system drives to block USB worm propagation.
9. **Final Verification Scan**: Audits memory space to confirm zero remaining malicious processes.

---

## Usage Instructions

### Prerequisites

- Windows PowerShell 5.1 or PowerShell 7+
- Administrator Privileges

### Execution

Launch an elevated PowerShell terminal (Run as Administrator) and run:

```powershell
Set-ExecutionPolicy Unrestricted -Scope Process -Force
& ".\remove_synaptics_malware.ps1"
```

> **Important**: Restart the host computer immediately after script completion to finalize registry and process state changes.

---

## Post-Remediation Guidance

1. **Credential Reset**: Change passwords for all accounts accessed on the infected machine, as Trojan components may capture credentials.
2. **Full System Scan**: Run a secondary full disk scan using Microsoft Defender or Malwarebytes.
3. **Removable Media Inspection**: Insert all external USB drives and run the script to ensure offline drives are disinfected.

---

## Disclaimer

This repository and associated scripts are provided for educational, research, and system administration purposes only. Always test scripts in a controlled environment before deploying across production systems.
