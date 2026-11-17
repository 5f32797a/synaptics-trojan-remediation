# Reverse Engineering & Comprehensive Crash Analysis: `cache_0321_nop_exit.exe`

## Overview

This analysis documents the **Root Cause Analysis & Final Patch** for the crash issue when clicking the **`启动`** (Start) button in `cache_0321_nop_exit.exe` and `cache_0321_patched.exe`.

---

## Technical Root Cause Analysis: Access Violation Crash (0xC0000005)

When clicking **`启动`** (Start) while testing offline or without `EternalReturn.exe` active:

1. The program executes `sub_40F18D`, which proceeds to invoke `sub_40F7B0` (The Game Memory Hook & DLL Injection Engine).
2. Inside `sub_40F7B0`:
   * It attempts to locate the window class `UnityWndClass` ("Eternal Return") and obtain a Process Handle.
   * Because `EternalReturn.exe` is **NOT running**, `FindWindowA` / `GetWindowThreadProcessId` returns `0` (NULL handle).
   * `sub_40F7B0` immediately attempts to dereference `[NULL + 0x0C]` and read process memory (`sub_40FDC7` / `sub_40FF11`).
3. Reading/Writing at `0x00000000` triggers a severe **Windows Access Violation (0xC0000005)** memory exception, causing Windows to terminate the process instantly.

---

## Applied Patches (Memory Injection Neutralization)

To prevent the Access Violation crash when clicking **`启动`** without the game process active:

| Target Function | Address (VA) | File Offset | Original Bytes | Applied Patch | Effect |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `sub_40F7B0` | `0x40F7B0` | `0x0F7B0` | `55 89 E5 81` | `C3 90 90 90` (`retn`) | Neutralizes Game Memory Hook Engine |
| `sub_40FDC7` | `0x40FDC7` | `0x0FDC7` | `55 89 E5 81` | `C3 90 90 90` (`retn`) | Neutralizes Process Memory Reader |
| `sub_40FF11` | `0x40FF11` | `0x0FF11` | `55 89 E5 81` | `C2 08 00 90` (`retn 8`) | Neutralizes Process Memory Injector |

---

## Verified Targets

Both binaries have been fully updated and verified:
* [cache_0321_nop_exit.exe](file:///c:/Users/cynicality/Desktop/Code/CC/cache_0321_nop_exit.exe)
* [cache_0321_patched.exe](file:///c:/Users/cynicality/Desktop/Code/CC/cache_0321_patched.exe)
