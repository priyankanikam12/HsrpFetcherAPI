# HSRP Daily Fetcher — Complete Deployment Guide

## Project Structure

```
HsrpFetcher/
├── Controllers/
│   └── HsrpOrdersController.cs   ← REST API endpoints
├── Data/
│   └── AppDbContext.cs            ← EF Core DB context
├── Models/
│   ├── HsrpOrder.cs               ← DB table model
│   ├── HsrpFetchLog.cs            ← Fetch log table model
│   └── HsrpApiDto.cs              ← API response DTOs
├── Services/
│   ├── HsrpApiService.cs          ← Calls external HSRP API
│   └── HsrpSyncService.cs         ← Fetches + saves to DB
├── Workers/
│   └── DailyFetchWorker.cs        ← Background daily scheduler
├── appsettings.json               ← Config (API key, DB, schedule)
├── Program.cs                     ← App entry point
├── HsrpFetcher.csproj
├── create_tables.sql              ← Manual SQL table creation
└── service-manager.ps1            ← Windows Service installer
```

---

## STEP 1 — Prerequisites

Install on your Windows Server:
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8)
- SQL Server access to your RDS instance
- PowerShell (run as Administrator)

---

## STEP 2 — Create Tables in Database

Connect to your RDS SQL Server and run the SQL script:

```sql
-- Option A: Using SQLCMD
sqlcmd -S epc-db.ccbwwugws73u.us-east-1.rds.amazonaws.com,1433 ^
       -U admin -P "Admin-123-456" ^
       -d IOT_DATA -i create_tables.sql

-- Option B: Paste create_tables.sql into SSMS and execute
```

This creates:
- `HsrpOrders` — stores all vehicle order records
- `HsrpFetchLogs` — tracks every daily sync run

---

## STEP 3 — Publish the Application

Open Command Prompt or PowerShell in the project folder:

```powershell
# Publish as self-contained Windows exe
dotnet publish -c Release -r win-x64 --self-contained true -o C:\Services\HsrpFetcher
```

Or for framework-dependent (smaller size, requires .NET on server):
```powershell
dotnet publish -c Release -o C:\Services\HsrpFetcher
```

---

## STEP 4 — Install as Windows Service

Open PowerShell as Administrator:

```powershell
# Navigate to project folder
cd C:\path\to\HsrpFetcher

# Install and auto-start service
.\service-manager.ps1 -Action install -PublishPath "C:\Services\HsrpFetcher"
```

---

## STEP 5 — Verify Service is Running

```powershell
# Check status
.\service-manager.ps1 -Action status

# View logs in Event Viewer:
# Windows Logs → Application → Source: HsrpDailyFetcher
```

---

## STEP 6 — Test the API (Swagger UI)

Once running, open browser:
```
http://localhost:5000
```
Swagger UI loads automatically with all endpoints.

---

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/HsrpOrders` | Get all orders (paginated, filterable) |
| GET | `/api/HsrpOrders/today` | Get today's orders only |
| POST | `/api/HsrpOrders/sync` | Manually trigger a sync now |
| GET | `/api/HsrpOrders/logs` | View fetch history & errors |
| GET | `/api/HsrpOrders/summary` | Orders grouped by dealer |

### Filter Examples

```
GET /api/HsrpOrders?dealerCode=CUS0174
GET /api/HsrpOrders?fromDate=2026-05-01&toDate=2026-05-22
GET /api/HsrpOrders?chassisNo=P6DEC
GET /api/HsrpOrders?page=2&pageSize=50
```

---

## Scheduler Configuration (appsettings.json)

```json
"Scheduler": {
  "FetchTimeUtc": "02:00",   ← Run at 2:00 AM UTC daily (7:30 AM IST)
  "RunOnStartup": true       ← Also fetch once when service starts
}
```

To change schedule, edit `appsettings.json` and restart:
```powershell
.\service-manager.ps1 -Action restart
```

---

## Service Management Commands

```powershell
.\service-manager.ps1 -Action install     # Install + start
.\service-manager.ps1 -Action start       # Start service
.\service-manager.ps1 -Action stop        # Stop service
.\service-manager.ps1 -Action restart     # Restart service
.\service-manager.ps1 -Action uninstall   # Remove service
.\service-manager.ps1 -Action status      # View current status
```

---

## Manual Sync via API

Trigger an immediate fetch without restarting:
```bash
curl -X POST http://localhost:5000/api/HsrpOrders/sync
```

With a specific date:
```bash
curl -X POST "http://localhost:5000/api/HsrpOrders/sync?startDate=2026-05-22"
```

---

## View Logs

```powershell
# Windows Event Viewer (GUI)
eventvwr.msc → Windows Logs → Application

# Or query logs via API
curl http://localhost:5000/api/HsrpOrders/logs?last=10
```

---

## Duplicate Prevention

The system automatically skips records where the combination of:
- `ChassisNo` + `VehicleRegNo` + `OrderCreationDate`

already exists in the database. Safe to run multiple times per day.
