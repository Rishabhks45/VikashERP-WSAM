<div align="center">

# VikashERP-WSAM

**Modern Full-Stack ERP System built with Blazor WebAssembly, ASP.NET Core (.NET 10), Clean Architecture & PostgreSQL**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Blazor WASM](https://img.shields.io/badge/Blazor-WebAssembly-512BD4?style=for-the-badge&logo=blazor&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-EF%20Core%2010-4169E1?style=for-the-badge&logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Tailwind CSS](https://img.shields.io/badge/Tailwind%20CSS-v4.3-06B6D4?style=for-the-badge&logo=tailwindcss&logoColor=white)](https://tailwindcss.com/)

*Standalone WebAssembly frontend paired with a decoupled Clean Architecture REST API.*  
*(Legacy Blazor Server version: [Rishabhks45/VikashERP](https://github.com/Rishabhks45/VikashERP))*

</div>

---

## ✨ Features & Modules

- **Authentication & Security** — JWT Bearer authentication with refresh token support, role/policy-based authorization, password reset flows, and protected admin safeguards.
- **Inventory & Catalog** — Products, categories, real-time inventory tracking, and media/file uploads with client-side image cropping.
- **Sales & Purchases** — End-to-end order, sales, and purchase management with PDF document generation (`QuestPDF`) and Excel workflows (`EPPlus`).
- **Partners & Stakeholders** — Customer (and customer shop), supplier, and broker management.
- **Finance & HR** — Expense tracking, salary configuration, and holiday management.
- **Organization & Communications** — Multi-timezone support, organization branding/settings, dark mode, and customizable email templates.

---

## 🛠️ Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Frontend (`VikashERP.Web.Wasm`)** | Blazor WebAssembly (`.NET 10`), Tailwind CSS `v4.3` (compiled locally via MSBuild), FluentValidation, Blazored.FluentValidation, Cropper.Blazor, EPPlus |
| **API (`VikashERP.API`)** | ASP.NET Core Web API (`.NET 10`), JWT Bearer Auth, Swagger / OpenAPI (`Swashbuckle.AspNetCore`) |
| **Application (`VikashERP.Application`)** | CQRS with `MediatR`, `FluentValidation`, `QuestPDF` |
| **Infrastructure (`VikashERP.Infrastructure`)** | Entity Framework Core 10, PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL`), Repository Pattern |
| **Shared (`VikashERP.SharedKernel`)** | Shared contracts, settings, services, and database helper scripts |

---

## 📂 Solution Structure

```text
VikashERP-WSAM/
├── VikashERP.Wasm.sln
├── VikashERP.Web.Wasm/                 # Standalone Blazor WebAssembly SPA + Tailwind v4
├── backend/
│   ├── VikashERP.API/                  # REST API, Controllers, Swagger, JWT & CORS config
│   ├── VikashERP.Application/          # MediatR commands/queries, validators, PDF generation
│   ├── VikashERP.Domain/               # Entities, constants, domain interfaces
│   ├── VikashERP.Infrastructure/       # EF Core DbContext, PostgreSQL, repositories, auth
│   └── VikashERP.SharedKernel/         # Shared DTOs, settings, SQL maintenance scripts
├── Tests/
│   └── VikashERP.Web.Wasm.Auth.Tests/  # Auth regression & verification checks
└── WASM_DEPLOYMENT.md                  # Production hosting & deployment checklist
```

---

## ⚙️ Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) & `npm` (used by MSBuild to compile Tailwind CSS locally)
- [PostgreSQL](https://www.postgresql.org/) (use a dedicated/isolated database, separate from any legacy production DB)
- Trusted local HTTPS dev certificate:
  ```bash
  dotnet dev-certs https --trust
  ```

---

## 🚀 Getting Started (Local Development)

### 1. Clone the repository
```bash
git clone https://github.com/Rishabhks45/VikashERP-WSAM.git
cd VikashERP-WSAM
```

### 2. Configure API secrets & environment
Before running `VikashERP.API`, configure your environment variables or User Secrets (`dotnet user-secrets` inside `backend/VikashERP.API`). **Never commit real secrets.**

Required settings:
- `ConnectionStrings__DefaultConnection` — PostgreSQL connection string
- `Jwt__SecretKey` — Signing key for JWT tokens
- `Encryption__MasterKey` — Encryption key (if required by your environment)
- `SendGridSettings` — Email delivery configuration (if using email features)
- `ClientApp__BaseUrl` — Frontend base URL (e.g., `https://localhost:7298`)
- `Cors__WebOrigins__<index>` — Allowed WASM origin (`https://localhost:7298`, and `http://localhost:5091` if using HTTP)

> **Database Prerequisite:** If pointing at an existing database created from an older schema, run the idempotent script `backend/VikashERP.SharedKernel/Database/AddProtectedAdminFlag.sql` first. Fresh installs using `Tables/Users.sql` already include this column.

### 3. Run the Backend API
```bash
dotnet run --project backend/VikashERP.API --launch-profile https
```
- **HTTPS:** `https://localhost:7014` (Swagger UI available at `/swagger`)
- **HTTP:** `http://localhost:5290`

### 4. Run the Blazor WASM Frontend
In a separate terminal:
```bash
dotnet run --project VikashERP.Web.Wasm --launch-profile https
```
- **HTTPS:** `https://localhost:7298`
- **HTTP:** `http://localhost:5091`

> The frontend development config (`VikashERP.Web.Wasm/wwwroot/appsettings.Development.json`) points to `https://localhost:7014/` by default.

---

## 🧪 Build, Test & Publish

### Build the entire solution
```bash
dotnet build VikashERP.Wasm.sln -c Release
```

### Run Auth checks
```bash
dotnet run --project Tests/VikashERP.Web.Wasm.Auth.Tests -c Release
```

### Publish the WASM static frontend
```bash
dotnet publish VikashERP.Web.Wasm/VikashERP.Web.Wasm.csproj -c Release -o artifacts/vikasherp-web
```
Deploy the generated `artifacts/vikasherp-web/wwwroot` directory to any static host (Nginx, Cloudflare Pages, Azure Static Web Apps, etc.).

---

## 📖 Deployment Guide

For production CORS configuration, `.wasm` MIME types, SPA fallback routing, and browser token/session behavior, see **[WASM_DEPLOYMENT.md](./WASM_DEPLOYMENT.md)**.
