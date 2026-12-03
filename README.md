# 🏋️ Power Fitness — Gym Management System

A full-featured, multi-layered **Gym Management System** built with **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core**, and **SQL Server**. Designed to manage gym operations end-to-end — from members, trainers, and subscription plans to session scheduling, bookings, attendance tracking, real-time filtering, and database auditing.

---

## ✨ Key Features

### 🔐 Authentication & Security
- **ASP.NET Core Identity** with cookie-based authentication (`GymApp.AuthCookie`).
- Role-based setup (`Admin`, `Trainer`, `Member`) with automatic seeding on startup.
- Protected management routes via `[Authorize]` with `/Account/Login` as the default entry point.

### 📊 Interactive Dashboard
- Real-time overview metrics including **Total Members**, **Active Members**, **Trainers Count**, and breakdown of **Upcoming**, **Ongoing**, and **Completed** sessions.

### 👥 Members & Trainers Management
- Full CRUD operations with detailed profiles, addresses, and **Member Health Records** (Height, Weight, Blood Type, Notes).
- **Image Upload & Cropping:** Built-in client-side interactive image cropper (`Cropper.js`) with custom file extension (`.jpg`, `.jpeg`, `.png`) and max file size (10 MB) validation attributes.
- Egyptian phone number validation (`010`, `011`, `012`, `015`) and unique email enforcement via **FluentValidation**.
- Trainer specializations (`GeneralFitness`, `Yoga`, `Boxing`, `CrossFit`).

### 💳 Plans & Flexible Memberships
- Create, edit, activate, or deactivate membership plans with pricing and duration tracking.
- **Custom Start Date & Live Preview:** Choose today's date or schedule a future **Membership Start Date** with an instant client-side preview of the plan duration and calculated **End Date**.
- **Overlap Prevention:** Server-side validation prevents conflicting active or upcoming memberships for the same member.
- Automatic status classification (`Active`, `Upcoming`, `Expired`) and membership cancellation.

### 📅 Training Sessions, Bookings & Attendance
- Schedule sessions linked to categories and trainers with capacity and available slot tracking.
- Separate management views for **Upcoming Sessions** (member bookings & cancellations) and **Ongoing Live Sessions** (real-time attendance marking).

### ⚡ Live Search, Filtration, Sorting & Capsule Pagination
- **Real-Time AJAX Filtering (`live-filter.js`):**
  - **Debounced Live Search (200ms):** Results filter as you type without full page reloads, backed by `AbortController` to prevent race conditions.
  - **Instant Dropdown Filters & Sorting:** Immediate updates across all modules (Members, Trainers, Plans, Sessions, Memberships, and Session Bookings/Attendance).
  - **URL State Sync:** Automatically keeps query parameters in sync with browser history.
- **Custom Pill Pagination (`_PaginationPartial.cshtml`):** Clean floating capsule pagination (6 items per page) with a direct *"Go to page"* jump control that preserves all active search/filter/sort parameters.

### 🛡️ Database Auditing & Structured Logging
- **Automatic Audit Columns & Audit Trail:** `GymDbContext` automatically populates `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` (via `IAuditableEntity` and `ICurrentUserService`) and records `Create`, `Update`, and `Delete` changes to the `AuditLogs` table in SQL Server.
- **Serilog Logging:** Console and daily rolling file logs (`Logs/gym-.log`) with 30-day retention.

---

## 🏗️ Architecture & Project Structure

The solution follows a clean **3-Tier Architecture** (`GYM.sln`):

```text
GYM/
├── GYM.DAL/                        # Data Access Layer
│   ├── Data/
│   │   ├── Configurations/         # EF Core Fluent API entity configurations
│   │   ├── Migrations/             # EF Core database migrations
│   │   ├── AuditEntry.cs           # Change-tracker helper for AuditLogs
│   │   └── GymDbContext.cs         # IdentityDbContext + automatic auditing
│   ├── Models/                     # Domain entities (Member, Trainer, Plan, Session, etc.)
│   │   └── Enums/                  # Gender, Specialties enums
│   └── Services/                   # ICurrentUserService abstraction
│
├── GYM.BLL/                        # Business Logic Layer
│   └── Repositories/
│       ├── Interfaces/             # IGenericRepository<T>, IUnitOfWork
│       └── Implementations/        # GenericRepository<T>, UnitOfWork
│
├── GYM/                            # Presentation Layer (ASP.NET Core MVC)
│   ├── Attributes/                 # Custom file validation attributes
│   ├── Controllers/                # Account, Home, Member, Trainer, Plan, Session, MemberPlan, MemberSession
│   ├── Helpers/                    # DbInitializer, DocumentSettings, MappingProfiles (AutoMapper)
│   ├── Services/                   # CurrentUserService (HttpContext user resolution)
│   ├── Validators/                 # FluentValidation rules for ViewModels
│   ├── ViewModels/                 # ViewModels & PaginatedList<T>
│   ├── Views/                      # Razor views & shared partials (_Layout, _PaginationPartial)
│   ├── wwwroot/                    # Static assets, CSS, JS (live-filter.js, image-cropper.js)
│   ├── appsettings.json            # Connection strings & Serilog settings
│   └── Program.cs                  # App startup, DI, Identity, Serilog & DB seeding
```

---

## 🛠️ Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Framework** | .NET 10.0, ASP.NET Core MVC |
| **Database & ORM** | SQL Server, Entity Framework Core 10.0.15 |
| **Authentication** | ASP.NET Core Identity |
| **Mapping & Validation** | AutoMapper 17.0.0, FluentValidation 11.3.1 |
| **Logging** | Serilog (`Serilog.AspNetCore`, `Serilog.Sinks.File`) |
| **Frontend & UI** | Bootstrap 5, Bootstrap Icons, Font Awesome 6, jQuery 3.7.1, Toastr.js, Cropper.js 1.6.2, Vanilla JS (AJAX) |

---

## 🚀 Getting Started

### Prerequisites
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (LocalDB, Express, or Developer Edition)
- Visual Studio 2022/2026, Rider, or VS Code

### 1. Clone the Repository
```bash
git clone https://github.com/OmarAbdelsalam717/GYM-Managment-System.git
cd GYM-Managment-System
```

### 2. Configure the Database Connection
Update the `DefaultConnection` string in `appsettings.json` if your SQL Server instance differs from `.`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=GymManagementDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;"
}
```

### 3. Apply Entity Framework Migrations
Run the following command from the project root directory to create the database and apply all migrations:

```bash
dotnet ef database update
```

*(If `dotnet-ef` is not installed globally, install it using `dotnet tool install --global dotnet-ef`.)*

### 4. Run the Application
```bash
dotnet run
```
Or open `GYM.sln` in Visual Studio and press **F5**.

The application will launch at:
- HTTPS: `https://localhost:7278/Account/Login`
- HTTP: `http://localhost:5236/Account/Login`

---

## 🔑 Default Admin Credentials

On first startup, `DbInitializer` automatically creates the roles (`Admin`, `Trainer`, `Member`) and seeds a default Administrator account:

| Field | Value |
| :--- | :--- |
| **Email** | `admin@gym.com` |
| **Password** | `Admin@123456` |

> ⚠️ **Note:** Change the default admin password before deploying to a production environment.

---

## 📸 Modules Overview

| Module | Route | Capabilities |
| :--- | :--- | :--- |
| **Login** | `/Account/Login` | Secure sign-in & cookie session management |
| **Dashboard** | `/Home/Index` | Live KPI overview for members, trainers & sessions |
| **Members** | `/Member` | CRUD, health records, photo cropper, live search/filter/sort |
| **Trainers** | `/Trainer` | CRUD, specialties, photo cropper, live search/filter/sort |
| **Plans** | `/Plan` | CRUD, pricing/duration tiers, activate/deactivate, live filters |
| **Memberships** | `/MemberPlan` | Enroll with custom start date, auto end-date preview, overlap checks |
| **Sessions** | `/Session` | Manage class schedule, capacity, trainer/category filters |
| **Schedule & Attendance** | `/MemberSession` | Upcoming bookings, ongoing live attendance check-in |
