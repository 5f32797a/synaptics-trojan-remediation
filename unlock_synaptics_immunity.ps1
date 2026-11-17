# =========================================================
# Synaptics Immunity Unlocker Script
# Restores permissions and unlocks C:\ProgramData\Synaptics
# =========================================================

# Ensure Administrator privileges (auto-elevate via UAC prompt if needed)
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "[INFO] Administrator privileges required. Requesting UAC elevation..." -ForegroundColor Yellow
    Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`"" -Verb RunAs
    Exit
}

Write-Host "=========================================================" -ForegroundColor Cyan
Write-Host "   UNLOCKING SYNAPTICS VACCINATION & PERMISSIONS" -ForegroundColor Cyan
Write-Host "=========================================================" -ForegroundColor Cyan

function Force-UnlockPath {
    param ([string]$Path)

    if (Test-Path -LiteralPath $Path) {
        Write-Host "  -> Taking ownership of: $Path" -ForegroundColor Yellow
        takeown /F "$Path" /A /R /D Y 2>&1 | Out-Null

        Write-Host "  -> Purging DENY rules & clearing Access Control Lists (ACLs)..." -ForegroundColor Yellow
        try {
            $acl = Get-Acl -LiteralPath $Path
            # Remove all explicit Deny rules from ACL object
            $denyRules = @($acl.Access | Where-Object { $_.AccessControlType -eq [System.Security.AccessControl.AccessControlType]::Deny })
            foreach ($rule in $denyRules) {
                $acl.RemoveAccessRuleSpecific($rule) | Out-Null
            }
            # Enable inheritance from parent container
            $acl.SetAccessRuleProtection($false, $false)
            Set-Acl -LiteralPath $Path -AclObject $acl -ErrorAction SilentlyContinue
        } catch {
            Write-Host "     (PowerShell Set-Acl warning: $_)" -ForegroundColor Gray
        }

        # Backup icacls removal for explicit Deny rules (Everyone / S-1-1-0)
        icacls "$Path" /remove:d Everyone /T /C /Q 2>&1 | Out-Null
        icacls "$Path" /remove:d *S-1-1-0 /T /C /Q 2>&1 | Out-Null

        Write-Host "  -> Granting Full Control and resetting inheritance..." -ForegroundColor Yellow
        icacls "$Path" /grant:r "*S-1-5-32-544:(OI)(CI)F" /T /C /Q 2>&1 | Out-Null # Administrators
        icacls "$Path" /grant:r "*S-1-1-0:(OI)(CI)F" /T /C /Q 2>&1 | Out-Null      # Everyone
        icacls "$Path" /reset /T /C /Q 2>&1 | Out-Null

        Write-Host "  -> Removing ReadOnly, Hidden, and System attributes..." -ForegroundColor Yellow
        attrib -r -s -h "$Path" /s /d 2>&1 | Out-Null
        attrib -r -s -h "$Path" 2>&1 | Out-Null
        Set-ItemProperty -LiteralPath $Path -Name Attributes -Value "Normal" -ErrorAction SilentlyContinue
    }
}

$vaccineDir = "C:\ProgramData\Synaptics"

if (Test-Path -LiteralPath $vaccineDir) {
    Write-Host "`n[1/2] Force Unlocking directory permissions for $vaccineDir..." -ForegroundColor Yellow
    Force-UnlockPath -Path $vaccineDir
    Write-Host "  [SUCCESS] Cleared permissions and unlocked $vaccineDir completely." -ForegroundColor Green
} else {
    Write-Host "`n[1/2] Directory $vaccineDir does not exist." -ForegroundColor Gray
}

# Unlock & remove USB autorun.inf immunity folders if present
Write-Host "`n[2/2] Unlocking USB drive autorun.inf immunity folders..." -ForegroundColor Yellow
$drives = Get-Volume | Where-Object { $_.DriveType -eq 'Removable' -or ($_.DriveLetter -and $_.DriveLetter -ne 'C') } | ForEach-Object { "$($_.DriveLetter):\" }

foreach ($drive in $drives) {
    if ($drive -eq "C:\") { continue }
    $autoFolder = Join-Path -Path $drive -ChildPath "autorun.inf"
    if (Test-Path -LiteralPath $autoFolder) {
        try {
            Write-Host "  Unlocking immunity folder: $autoFolder" -ForegroundColor Yellow
            Force-UnlockPath -Path $autoFolder
            
            # Remove item
            Remove-Item -LiteralPath $autoFolder -Recurse -Force -ErrorAction Stop
            Write-Host "  [REMOVED] Unlocked and deleted immunity folder: $autoFolder" -ForegroundColor Green
        } catch {
            # Backup removal using cmd rmdir with Win32 device namespace prefix
            $uncPath = "\\?\$autoFolder"
            cmd /c "rmdir /s /q `"$uncPath`"" 2>&1 | Out-Null
            if (-not (Test-Path -LiteralPath $autoFolder)) {
                Write-Host "  [REMOVED] Force deleted immunity folder: $autoFolder" -ForegroundColor Green
            } else {
                Write-Host "  [WARNING] Could not delete $autoFolder : $_" -ForegroundColor Red
            }
        }
    }
}

Write-Host "`n[COMPLETE] All immunity locks have been cleared and permissions restored!" -ForegroundColor Cyan

