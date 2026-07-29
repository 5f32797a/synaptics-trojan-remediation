# Synaptics 악성코드 / 웜 — 리버스 엔지니어링 분석 및 자동 치료 스위트

[English](README.md) | [한국어 (Korean)](README_KR.md)

**Synaptics 백도어 트로이목마 / USB 웜** 악성코드 패밀리(`Synaptics.exe`)에 대한 리버스 엔지니어링 상세 분석 문서 및 PowerShell 기반 자동 치료/백신 프레임워크입니다.

---

## 위협 개요 및 기술 해시 (Threat Overview & Technical Hashes)

| 파일명 (Artifact Name) | 역할 / 분류 (Role / Classification) | SHA-256 해시 | MD5 해시 | 서브시스템 / 컴파일러 |
| :--- | :--- | :--- | :--- | :--- |
| **`Synaptics.exe`** | 설치된 핵심 페이로드 (Installed Core Payload) | `A3111567E024574FC8AF66CC07038318DEC33573D424CD42ED405317FF1B0C3E` | `2202355FD6995D490D740B649D0F39B6` | Delphi 32-bit PE |
| **`0321.exe`** | Delphi 바인더 / 드롭퍼 (Binder Dropper) | `CE56F53E16D8CEC445AC2CF61EAA1E607D85C2EA8994B1CD6C6F7E9BDE0C029B` | `A5500A1FBD5F913ADCF8C434E7233C4D` | Delphi 32-bit PE |
| **`._cache_0321.exe`** | 추출된 리소스 페이로드 (Eternal Return 트레이너) | `484B217B062D46B46DDEDE004715ADC1E71BB0591D0B0E961CB7747253B7D639` | `40AB66E2F7F0581B8C4554473222CC05` | UPX Packed PE |

---

## 침해 지표 (Indicators of Compromise - IoCs)

### 네트워크 지표 (Network Indicators)

| 유형 | 값 (Value) | 설명 (Description) |
| :--- | :--- | :--- |
| **Domain** | `xred.mooo.com` | 주 명령 제어(C2) 서버 |
| **Port** | `1199` | C2 통신 포트 (TCP) |
| **URL** | `http://freedns.afraid.org/api/?action=getdyndns&sha=a30fa98efc092684e8d1c5cff797bcc613562978` | 동적 DNS 확인 API |
| **URL** | `https://www.dropbox.com/s/zhp1b06imehwylq/Synaptics.rar?dl=1` | 2차 페이로드 다운로드 주소 |
| **URL** | `http://xred.site50.net/syn/Synaptics.rar` | 2차 페이로드 다운로드 주소 |
| **URL** | `https://docs.google.com/uc?id=...&export=download` | Google Drive 페이로드 다운로드 (다수 ID) |

### 유출 계정 정보 (Hardcoded Exfiltration Accounts)

- **SMTP 계정:** `xredline2@gmail.com`
- **SMTP 비밀번호:** `xredline2!!x_xr`
- **탈취 데이터 수신 이메일:** `xredline1@gmail.com`

### 호스트 흔적 (Host Artifacts)

- **레지스트리 자동 실행 키:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` -> `Synaptics Pointing Device Driver`
- **레지스트리 자동 실행 키:** `HKLM\Software\Microsoft\Windows\CurrentVersion\Run` -> `Synaptics Pointing Device Driver`
- **악성코드 생성 경로:** `C:\ProgramData\Synaptics\Synaptics.exe`
- **USB 감염 흔적:** 이동식 드라이브 루트 경로에 `autorun.inf` 및 숨김 처리된 `Synaptics.exe` 생성

---

## 위협 인텔리전스 및 생태계 문맥 (Threat Intelligence & Ecosystem Context)

**WatchGuard Threat Lab**의 보안 연구에 따르면, **XRed Backdoor**(`Synaptics.exe`의 핵심 엔진)는 **Anonymous 랜섬웨어**, **AzzaSec**, **BlackSkull**, **GhosHacker** 등 여러 주요 위협 그룹 및 랜섬웨어 변종의 초기 침투 및 추가 페이로드 전달 메커니즘으로 사용됩니다.

### 공격 체인(Kill Chain) 연동 흐름:
1. **초기 침투 및 지속성 확보:** 시스템 침투 후 레지스트리 자동 실행(`Synaptics Pointing Device Driver`) 등록 및 키로깅 함수 Hooking 시작
2. **C2 및 보트넷 작동:** TCP 1199 포트를 통해 `xred.mooo.com`과 지속적인 백도어 통신 유지
3. **페이로드 전달 (랜섬웨어 드롭퍼):** 외부 서비스(Dropbox, Google Drive 등)에서 암호화된 압축 파일(`Synaptics.rar`)을 추가 다운로드하여 랜섬웨어 또는 파괴형 악성 도구 실행

*_참고 자료: [WatchGuard Ransomware Tracker — Anonymous Ransomware](https://www.watchguard.com/wgrd-security-hub/ransomware-tracker/anonymous)_*

---

## 리버스 엔지니어링 및 실행 아키텍처

**IDA Pro**를 사용한 디컴파일 및 의심 코드 분석 결과, 최초 드롭퍼 실행(`0321.exe`)부터 핵심 페이로드(`Synaptics.exe`)의 배포 및 작동에 이르는 다단계 실행 아키텍처는 다음과 같습니다.

```mermaid
graph TD
    A[사용자 실행: 0321.exe] -->|sub_477AD8: 리소스 추출| B1[위장 디코이 드롭: ._cache_0321.exe]
    A -->|sub_498B40: 은닉 설치| B2[목표 경로: C:\ProgramData\Synaptics\Synaptics.exe]
    
    B1 -->|실행 및 숨김| C1[Eternal Return 트레이너 페이로드]
    
    B2 -->|sub_47423C: 뮤텍스 잠금| C2[Win32 뮤텍스: Synaptics2X]
    C2 -->|sub_47357C: 레지스트리 지속성| D[Run 키 및 Winlogon 하이재킹]
    C2 -->|sub_498F04: 설정 로딩 엔진| E[하드코딩된 C2 및 유출 INI 설정 로드]
    
    E -->|xred.mooo.com:1199| F[백도어 C2 통신 연결]
    E -->|sub_458F6C: 키보드 훅| G[키로거 및 Gmail SMTP 데이터 유출]
    E -->|sub_4975D8: USB 웜 엔진| H[autorun.inf 및 숨김 Executable 전파]
    E -->|UpdateResourceA: PE 감염 모듈| I[파일 감염 모듈: 대상 EXE 리소스 수정]
```

### 디컴파일 코드 분석 및 서브시스템 상세

#### 1. 최초 드롭퍼 실행 및 디코이 추출 (`0321.exe` -> `sub_477AD8`)

- **리소스 추출 (`sub_477AD8`)**: `0321.exe` 실행 시 `sub_477AD8` 함수가 `FindResourceA`를 통해 내부 `RT_RCDATA` 리소스를 탐색합니다. 자신의 파일명 앞에 `._cache_` 접두사를 붙여 `._cache_0321.exe`를 생성하고, 내장된 UPX 압축 디코이 페이로드(Eternal Return 게임 트레이너)를 디스크에 추출 후 시스템 숨김 속성(`0x6`)을 적용하여 실행함과 동시에 `Synaptics.exe`를 설치합니다.

#### 2. 은닉 설치 및 작업 디렉토리 초기화 (`sub_498B40`, `sub_498998`)

- **디렉토리 생성 및 속성 설정 (`sub_498B40`)**: 현재 작업 경로가 `C:\ProgramData\Synaptics`인지 확인하고, 아닐 경우 해당 디렉토리를 생성 후 `Synaptics.exe`를 복사하고 `FILE_ATTRIBUTE_HIDDEN | FILE_ATTRIBUTE_SYSTEM` (`0x6`) 속성을 부여하여 숨깁니다.
- **백그라운드 프로세스 재실행 (`sub_498998`)**: `CreateProcessA`를 통해 생성된 `Synaptics.exe`를 실행하고, 즉시 `Forms::TApplication::Terminate()`를 호출하여 부모 설치 창을 종료시킴으로써 정상 프로그램처럼 위장합니다.

#### 3. 중복 실행 방지 뮤텍스 가드 (`sub_47423C`)

- **뮤텍스 초기화**: `"Synaptics2X"`라는 이름의 Win32 전역 뮤텍스 생성을 시도합니다.
- **실행 종료**: `GetLastError()`가 `183`(`ERROR_ALREADY_EXISTS`)을 반환하면 `sub_47423C`가 `true`를 반환하여 즉시 프로세스를 종료시킵니다.

#### 3. 레지스트리 지속성 메커니즘 (`sub_47357C`)

- **Run 키 수정**: Delphi의 `TRegistry` 클래스를 사용하여 `Software\Microsoft\Windows\CurrentVersion\Run` 경로의 `0x80000002`(`HKLM`) 및 `0x80000001`(`HKCU`) 키값을 수정합니다.
- **위장 등록**: 정상 터치패드 드라이버처럼 보이는 `Synaptics` 또는 `Synaptics Pointing Device`라는 이름으로 값 항목을 등록합니다.
- **Winlogon 하이재킹**: `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon` (`Userinit` 및 `Shell` 항목) 뒤에 악성 파일 경로를 추가합니다.

#### 4. C2 통신 및 동적 모듈 로딩 (`sub_495930`, `sub_495084`, `sub_497CF0`)

- **동적 DNS 확인**: `afraid.org/api` (FreeDNS)로 HTTP 요청을 보내 활성화된 C2 IP 주소를 동적으로 받아옵니다.
- **SSL 라이브러리 드롭퍼 (`sub_495084`)**: WinInet API(`0x84000000` 플래그의 `InternetOpenUrlA`)를 통해 `SSLLibrary.ddl`을 다운로드하고 `LoadLibraryA`로 메모리에 로드한 뒤, 암호화 통신에 필요한 OpenSSL 모듈(`libeay32.dll`, `ssleay32.dll`)을 디스크에 추출하고 `SSLLibrary.ddl`을 삭제합니다.
- **원격 INI 설정 및 업데이트 (`sub_497CF0`)**: 원격 `[CS]` INI 지시문(`VER`, `PORT`, `EXEURL1`)을 파싱합니다. 서버의 버전에 현재 버전보다 높으면 `EXEURL1`에서 최신 페이로드를 다운로드하여 실행합니다.

#### 5. 이동식 저장장치 웜 엔진 (`sub_4975D8`)

- **드라이브 순회**: `GetLogicalDrives()` 및 `GetDriveTypeA()`를 사용하여 사용 가능한 모든 마운트 드라이브(`C:`~`Z:`)를 순회합니다.
- **Autorun 주입**: `DRIVE_REMOVABLE` 또는 `DRIVE_FIXED` 볼륨이 감지되면 `Synaptics.exe` / `._cache_0321.exe`를 드라이브 루트에 복사하고, 해당 실행 파일을 가리키는 `autorun.inf`를 생성한 후 `Hidden + System` 속성을 부여합니다.

---

## 자동 치료 스위트 스크립트 (`remove_synaptics_malware.ps1`)

본 저장소에는 활성화된 감염을 무력화하고 재감염을 방지하기 위한 9단계 PowerShell 치료 및 백신 스크립트가 포함되어 있습니다.

### 9단계 치료 아키텍처

1. **프로세스 강제 종료**: `Synaptics.exe`, `0321.exe`, `._cache_0321.exe`와 일치하는 활성 프로세스를 탐지하고 강제 종료합니다.
2. **파일 시스템 정원**: `C:\ProgramData\Synaptics`, `C:\Users\All Users\Synaptics` 및 관련 SSL DLL(`libeay32.dll`, `ssleay32.dll`, `SSLLibrary.ddl`)을 삭제합니다. 잠긴 파일은 `takeown` 및 `icacls` 권한 재설정을 적용합니다.
3. **USB 및 이동식 미디어 치료**: `C:`부터 `Z:`까지의 드라이브를 스캔하여 악성 `autorun.inf` 및 `._cache_0321.exe`를 제거합니다.
4. **시스템 및 임시 폴더 정밀 스캔**: `%TEMP%`, `C:\Windows\Temp`, `%LOCALAPPDATA%`, `%APPDATA%` 내 악성 흔적을 재귀적으로 탐색하여 제거합니다.
5. **레지스트리 지속성 제거**: `HKLM`, `HKCU` 및 로드된 모든 사용자 하이브(`HKU\S-1-5-21-*\...\Run`)에서 악성 항목을 삭제하고 기본 Windows `Winlogon` (`Userinit`, `Shell`) 값을 복구합니다.
6. **예약된 작업 및 서비스 제거**: 등록된 지속성 작업 및 악성 Windows 서비스를 중지 및 삭제합니다.
7. **시작 프로그램 정원 및 DNS 캐시 초기화**: 시작 프로그램 단축아이콘을 제거하고 `Clear-DnsClientCache`를 실행하여 C2 도메인 캐시를 삭제합니다.
8. **백신 처방 및 디렉토리 잠금 (Immunization)**:
   - `C:\ProgramData\Synaptics` 디렉토리를 생성하고 `Everyone` 그룹에 대해 `Deny` (쓰기, 삭제, 파일생성 거부) ACL 규칙을 강제 적용합니다.
   - 보조 드라이브 루트에 읽기 전용 덤미 `autorun.inf` 디렉토리를 생성하여 USB 웜 전파를 차단합니다.
9. **최종 검증 스캔**: 메모리 공간을 다시 스캔하여 잔여 악성 프로세스가 없음을 최종 확인합니다.

---

## 사용 방법 (Usage Instructions)

### 사전 요구 사항

- Windows PowerShell 5.1 이상 또는 PowerShell 7+
- 관리자 권한 (Administrator Privileges)

### 실행 방법

관리자 권한으로 PowerShell 터미널을 열고 다음 명령어를 실행합니다.

```powershell
Set-ExecutionPolicy Unrestricted -Scope Process -Force
& ".\remove_synaptics_malware.ps1"
```

> **중요**: 레지스트리 및 프로세스 변경 사항을 완전하게 적용하기 위해 스크립트 실행 완료 직후 **시스템을 반드시 재부팅**하십시오.

---

## 치료 후 권장 조치 사항 (Post-Remediation Guidance)

1. **계정 비밀번호 변경**: 트로이목마 키로거 모듈에 의해 계정 정보가 유출되었을 수 있으므로, 해당 PC에서 로그인했던 모든 계정의 비밀번호를 변경하십시오.
2. **전체 시스템 검사**: Microsoft Defender 또는 Malwarebytes 등 신뢰할 수 있는 백신을 통해 전체 디스크 검사를 수행하십시오.
3. **이동식 미디어 검사**: 보유 중인 모든 외장 USB 드라이브를 연결한 후 스크립트를 재실행하여 오프라인 드라이브도 치료하십시오.

---

## 면책 조항 (Disclaimer)

본 저장소 및 관련 스크립트는 교육, 보안 연구 및 시스템 관리 목적으로만 제공됩니다. 운영 환경에 적용하기 전에 반드시 격리된 테스트 환경에서 먼저 검증하십시오.
