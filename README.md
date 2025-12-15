## Pharaonic Pesticide & Fertilizer Shop Management System

End‑to‑end management system for agricultural pesticide and fertilizer shops, built with **ASP.NET Core MVC**, **Entity Framework Core**, and **SQL Server**.  
The system covers daily operations (sales, returns, inventory, customers, reporting) with a modern, responsive UI and production‑ready architecture.

---

## 🔍 Overview

- **Domain**: Agricultural pesticide & fertilizer stores (retail/wholesale)
- **Style**: Clean, responsive Bootstrap UI with smooth animations
- **Architecture**: ASP.NET Core MVC + layered services + EF Core + SignalR
- **Status**: Production‑ready, fully documented, with real business workflows implemented

---

## 🌟 Key Features

- **Product & Inventory Management**
  - CRUD for products with rich metadata (category, colors, sizes, cost, wholesale/retail prices, QR code)
  - Stock tracking and **low‑stock alerts**
  - Automatic **profit margin** and stock value calculations

- **Customer & Credit Management**
  - Full customer profiles (multi‑phone, detailed address, history)
  - Automatic **balance / debt calculation** and transaction history
  - Customer activity and top customers reports

- **Advanced Cashier (Toggle Sale/Return)**
  - Single cashier screen with **smart toggle** (Sale ⇄ Return)
  - Mixed invoices: sell, return, and exchange in one transaction
  - Smart quantity sign handling (+ for sale, − for return)
  - Multiple payment types (cash, credit, partial)

- **Invoice & Payments**
  - Auto‑numbered invoices (sale, return, exchange)
  - Shipping types (e.g. Cairo / Post / No shipping)
  - Update payments later with automatic **remaining balance** recalculation
  - **WhatsApp invoice sharing** and **PDF exports**

- **Returns & Exchanges**
  - Structured return flow with reasons and stock roll‑back
  - Exchange tracking (old vs new products, price differences)
  - Full audit history for returns and exchanges

- **Smart Search System**
  - Debounced, instant search from database (ID, name, barcode/QR)
  - Category‑based and **advanced multi‑criteria search**
  - Popular products based on real sales data (no fake samples)
  - Keyboard shortcuts for power users

- **Daily Inventory & Reporting**
  - Automatic daily inventory snapshots (sales, cost, net profit, discounts, payments)
  - Financial and operational reports (top products, top customers, debts)
  - Excel export via **EPPlus**

- **Real‑Time Chat System**
  - Private and group conversations using **SignalR**
  - Message status (sent ✓, delivered ✓✓, read ✓✓ blue)
  - Typing indicators, online/offline presence, attachments (images/files)

- **Security & Activity**
  - ASP.NET Core **Identity** for authentication and authorization
  - Role/permission system with admin‑only areas
  - Activity log for critical operations (who did what and when)

---

## 🧰 Tech Stack

- **Backend**
  - ASP.NET Core 9.0 (MVC)
  - Entity Framework Core (Code‑First, Migrations)
  - SQL Server
  - SignalR (real‑time chat & live updates)
  - EPPlus (Excel export)

- **Frontend**
  - Bootstrap 5
  - JavaScript / jQuery
  - Responsive UI with smooth transitions & hover effects

- **Security**
  - ASP.NET Identity (login, roles, claims)
  - HTTPS, password hashing
  - Authorization attributes and custom permission attribute

---

## 🏛️ Architecture & Folder Structure

The solution follows a clean MVC separation with dedicated services and helpers:

- **`Controllers/`** – Feature‑oriented controllers (Cashier, Invoices, Products, Customers, Inventory, Admin, etc.)
- **`Models/`** – Domain entities and view models (Product, Customer, Invoice, InvoiceItem, DailyInventory, ExchangeTracking, ReturnTracking, Conversation, Message, etc.)
- **`Services/`** – Business logic (cashier workflow, WhatsApp integration, activity logging, financial calculations, chat service, search)
- **`Data/`** – `ApplicationDbContext` and EF Core configuration/migrations
- **`Views/`** – Razor views for all modules, including dashboards and cashier UI
- **`Hubs/`** – `ChatHub` for real‑time messaging
- **`Middleware/`** – Cross‑cutting concerns (e.g. branch context, first‑time setup)
- **`wwwroot/`** – Static assets (CSS, JS, fonts, libs, generated PDFs)

---

## 🔐 Authentication & Authorization

- **Authentication**
  - ASP.NET Core Identity with login/logout, password hashing, session management
  - Configurable session duration and “Remember me” behavior

- **Authorization**
  - Role‑based access control for admin, cashier, manager, etc.
  - Custom `RequirePermissionAttribute` to gate sensitive actions
  - All critical modules (admin, finance, reports) require authenticated users

---

## 🚀 Getting Started (Development)

### 1. Prerequisites

- **.NET SDK 9.0** (or the version configured in `PesticideShop.csproj`)
- **SQL Server** (local or remote)
- **Visual Studio / Rider / VS Code** with C# support

### 2. Clone the Repository

```bash
git clone https://github.com/<your-username>/<your-repo-name>.git
cd Sales_pro
```

### 3. Configure Database Connection

Edit `appsettings.json` (and/or `appsettings.Development.json`) and update the connection string:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=PesticideShopDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

### 4. Apply Migrations

```bash
dotnet ef database update
```

### 5. Run the Application

```bash
dotnet run --project PesticideShop.csproj
```

Then open `https://localhost:5001` (or the URL shown in the console / launch settings).

---

## 🧪 Testing & Quality

- Entity relationships and workflows are validated through:
  - EF Core migrations and constraints (foreign keys, indexes)
  - Realistic data flows for sales, returns, exchanges, and inventory
- The project includes **extensive internal documentation**:
  - `SYSTEM_REPORT.md` – full system report (features, DB design, performance)
  - `USAGE_GUIDE.md` – cashier flow and toggle logic
  - `SEARCH_SYSTEM_GUIDE.md` – smart search design
  - `CHAT_SYSTEM_README.md` – real‑time chat module

These documents are intended to demonstrate engineering depth and design decisions to reviewers.

---

## 🌱 Why This Project Is Relevant for Employers

- **Real Business Domain**  
  Implements real workflows for agricultural retail (inventory, credit, cash flow, logistics), not toy examples.

- **Engineering Depth**  
  Uses Identity, SignalR, advanced querying, background logic, and performance‑minded patterns with EF Core.

- **User‑Focused Design**  
  Smart cashier toggle, fast search, responsive dashboards, and WhatsApp/PDF integration are built from actual shop needs.

- **Production Orientation**  
  Activity logging, permissions, reports, backup strategy, and documentation are designed with real deployments in mind.

---

## 📌 Notes

- This repository is part of the **Pharaonic** suite of tools for managing agricultural businesses.
- For any questions, suggestions, or collaboration opportunities, feel free to open an issue or reach out.


