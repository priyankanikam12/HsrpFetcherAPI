# ================================================================
# HSRP Fetcher - Windows Service Management Script
# Run as Administrator in PowerShell
# ================================================================

param (
    [Parameter(Mandatory=$true)]
    [ValidateSet("install","uninstall","start","stop","status","restart")]
    [string]$Action,

    [string]$PublishPath = "C:\Services\HsrpFetcher"
)

$ServiceName   = "HsrpDailyFetcher"
$DisplayName   = "HSRP Daily Fetcher Service"
$Description   = "Fetches HSRP order data daily from Rosmerta API and stores in SQL Server."
$ExePath       = "$PublishPath\HsrpFetcher.exe"

function Ensure-Admin {
    if (-NOT ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        Write-Error "Please run this script as Administrator."
        exit 1
    }
}

switch ($Action) {

    "install" {
        Ensure-Admin

        if (-not (Test-Path $ExePath)) {
            Write-Error "Executable not found at: $ExePath"
            Write-Host "Please publish the project first using: dotnet publish -c Release -o $PublishPath"
            exit 1
        }

        $existing = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
        if ($existing) {
            Write-Warning "Service '$ServiceName' already exists. Use 'restart' or 'uninstall' first."
            exit 0
        }

        New-Service `
            -Name $ServiceName `
            -DisplayName $DisplayName `
            -Description $Description `
            -BinaryPathName $ExePath `
            -StartupType Automatic

        Start-Service -Name $ServiceName
        Write-Host "✅ Service '$ServiceName' installed and started." -ForegroundColor Green
        Get-Service -Name $ServiceName
    }

    "uninstall" {
        Ensure-Admin

        $existing = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
        if (-not $existing) {
            Write-Warning "Service '$ServiceName' not found."
            exit 0
        }

        Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
        sc.exe delete $ServiceName
        Write-Host "✅ Service '$ServiceName' uninstalled." -ForegroundColor Yellow
    }

    "start" {
        Ensure-Admin
        Start-Service -Name $ServiceName
        Write-Host "✅ Service started." -ForegroundColor Green
        Get-Service -Name $ServiceName
    }

    "stop" {
        Ensure-Admin
        Stop-Service -Name $ServiceName -Force
        Write-Host "✅ Service stopped." -ForegroundColor Yellow
        Get-Service -Name $ServiceName
    }

    "restart" {
        Ensure-Admin
        Restart-Service -Name $ServiceName -Force
        Write-Host "✅ Service restarted." -ForegroundColor Green
        Get-Service -Name $ServiceName
    }

    "status" {
        $svc = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
        if ($svc) {
            Write-Host "Service: $($svc.DisplayName)"
            Write-Host "Status : $($svc.Status)"
            Write-Host "Startup: $($svc.StartType)"
        } else {
            Write-Warning "Service '$ServiceName' is NOT installed."
        }
    }
}
