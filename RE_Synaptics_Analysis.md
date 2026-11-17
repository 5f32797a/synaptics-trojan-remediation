# Reverse Engineering Analysis: Synaptics.exe (XRed / Synaptics Worm)

> [!WARNING]
> This is a functional malware sample. It should only be handled in isolated environments. Do not execute this file on a production host.

## 1. Overview
The provided sample `Synaptics.exe` is a variant of the **Synaptics / XRed Worm**. It is a multi-functional malware written in Delphi/C++Builder that masquerades as the legitimate **Synaptics Pointing Device Driver** to evade detection.

Its primary capabilities include:
- **Persistence** via Registry `Run` keys.
- **USB and Network Spreading** via `autorun.inf` and executable infection.
- **Keylogging** and data exfiltration via email.
- **Command & Control (C2)** backdoor capabilities.
- **Dropper** functionality to download secondary payloads.

## 2. Decompilation Analysis

Using IDA Pro's Hex-Rays decompiler, several critical functions and configurations were identified. 

### 2.1 Configuration and Capabilities (sub_498F04)
The malware initializes its configuration in `sub_498F04`. It loads various settings, URLs, and feature flags, indicating a modular architecture.

**Command & Control (C2) Servers:**
- `xred.mooo.com`
- `http://freedns...`
- C2 Port: `1199`

**Drop/Download URLs:**
- `https://www.dropbox.com/s/zhp1b06imehwylq/Synaptics.rar?dl=1`
- `http://xred.site50.net/syn/Synaptics.rar`
- `https://docs.google.com...` (Partial URL found in memory)

**Exfiltration Credentials:**
The malware logs keystrokes and system data, then emails them to the attacker using hardcoded Gmail credentials:
- **Username:** `xredline2@gmail.com`
- **Password:** `xredline2!!x_xr`
- **Receiver:** `xredline1@gmail.com`

**Active Feature Flags:**
The configuration reveals the following active modules (`1.0` indicating True/Active):
- `USBHOOK`: Infects removable USB drives (often creating fake shortcuts or hiding folders).
- `DIRWATCHER`: Monitors directories for new files to infect.
- `KEYBOARDHOOK`: Keylogger module.
- `AUTOMAIL`: Automatically emails exfiltrated data every 1800 seconds (30 minutes).
- `AUTORUNINJ`: Creates `autorun.inf` files for legacy USB spreading.
- `EXEINJ`: Infects other `.exe` files on the host.

### 2.2 Persistence Mechanism (sub_47357C)
The malware ensures it runs on every boot by modifying the Windows Registry. The decompiled function `sub_47357C` uses Borland's `Registry::TRegistry` class.

- **Target Key:** `Software\Microsoft\Windows\CurrentVersion\Run`
- **Value Name:** `Synaptics Pointing Device Driver`
- **Value Data:** Path to the dropped `Synaptics.exe` (e.g., `C:\ProgramData\Synaptics\Synaptics.exe`).

The function takes arguments that allow it to target either `HKEY_LOCAL_MACHINE` (system-wide) or `HKEY_CURRENT_USER` (per-user) depending on its execution privileges.

### 2.3 Dropper and Execution
Analysis of imported functions reveals heavy usage of:
- `CreateFileA`, `WriteFile`, `CopyFileA`: Used to drop copies of itself (e.g., `Synaptics.exe`, `Synaptics.dll`, `Synaptics2X`).
- `UpdateResourceA`, `BeginUpdateResourceA`: Often used in file infection to inject malicious payloads into the `.rsrc` section of legitimate executables.
- `CreateProcessA`, `CreateThread`: Used to launch downloaded payloads or injected code.

## 3. Summary of Behavior
1. **Execution:** Upon execution, the malware copies itself to a hidden or system directory (frequently `C:\ProgramData\Synaptics\`).
2. **Persistence:** It adds a registry run key named `Synaptics Pointing Device Driver` pointing to the copied executable.
3. **Infection:** It begins hooking the keyboard for keylogging and watches for USB drives. If a USB is inserted, it drops itself onto the drive along with an `autorun.inf` file or malicious `.lnk` shortcuts.
4. **C2 & Exfiltration:** It establishes a connection to `xred.mooo.com` on port 1199, downloads secondary payloads (like `Synaptics.rar`), and periodically emails stolen keystrokes to the attacker's Gmail account.
