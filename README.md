# APQP Digitalization

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core%209-CC2927?style=flat-square&logo=microsoftsqlserver)

An enterprise **Advanced Product Quality Planning (APQP)** digitalization platform built with ASP.NET Core 9 MVC. Streamlines multi-phase NPI/quality workflows, document control, manager sign-offs, automated email reminders, and PDF reporting.

## Key Features

- **Multi-Phase APQP Workflow:** Structured tracking across Phase 1 (Voice of Customer, Assumptions, Conclusions), Phase 2, and Phase 3 build readiness.
- **Role-Based Approval System:** Dedicated Engineer and Manager dashboards with multi-stage phase approvals and audit trails.
- **Automated Reminder Background Service:** Scheduled email reminders for pending phase approvals via SMTP.
- **FTP Document Management:** Centralized attachment upload/download for phase evidence and engineering artifacts using `FluentFTP`.
- **PDF Report Generation:** Export formatted APQP summaries and phase sign-off reports via `iTextSharp`.
- **Secure Authentication:** BCrypt password hashing (`BCrypt.Net-Next`) with cookie-based session security.

## Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Backend** | ASP.NET Core 9.0 MVC (C#) |
| **Database & ORM** | Microsoft SQL Server, Entity Framework Core 9 |
| **Security** | BCrypt.Net-Next, Role-based Authorization |
| **Integrations** | FluentFTP, SMTP Email Service, iTextSharp PDF |
| **Frontend** | Razor Views, Bootstrap, jQuery |

## Getting Started

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server (LocalDB or SQL Server instance)

### Configuration
Configure connection strings, FTP, and SMTP settings via `dotnet user-secrets` or `appsettings.json`:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=APQP;User ID=YOUR_USER;Password=YOUR_PASS;Encrypt=True;TrustServerCertificate=True;"
```

### Run Locally

```bash
dotnet restore
dotnet ef database update
dotnet run
```

## Author

**Bhakti Pradana** — Full-Stack Software Engineer
