# Blog — ASP.NET Core MVC Blogging Platform

A full-featured web blogging platform built with **ASP.NET Core MVC (.NET 6)**, **Entity Framework Core**, and **SQL Server**, featuring user authentication, multi-language localization, content search, and a dedicated Admin Area.

---

## Key Features

- **User Authentication & Authorization:** Powered by **ASP.NET Core Identity** (`AccountController`) for secure registration, login, and role-based access control.
- **Admin Dashboard Area:** Dedicated `Areas/Admin` module for managing blog posts, pages, categories, and site administration.
- **Content & Post Management:** Structured controllers (`BlogController`, `PostController`, `PageController`, `HomeController`) using `ViewModels` for clean separation between domain models and views.
- **Multi-Language Localization:** Built-in localization support (`LanguageController`, `Resources`, `Microsoft.AspNetCore.Mvc.Localization`).
- **Search Functionality:** Dedicated `SearchController` for discovering posts and content across the platform.
- **Rich UX & Utilities:** Toast notifications (`AspNetCoreHero.ToastNotification`), CSV data handling (`CsvHelper`), and in-memory caching.

---

## Project Structure

```text
Blog.sln
└── Blog/
    ├── Areas/Admin/        # Administrative panel & management views
    ├── Controllers/        # Account, Blog, Home, Language, Page, Post, Search
    ├── Data/               # ApplicationDbContext & data configuration
    ├── Migrations/         # EF Core database migrations
    ├── Models/             # Domain models
    ├── ViewModels/         # Strongly-typed view models
    ├── Resources/          # Localization resource files
    ├── Views/              # Razor views
    ├── Utilites/           # Shared helpers and utilities
    └── wwwroot/            # Static frontend assets (CSS, JS, images)
```

---

## Tech Stack

| Category | Technologies |
| :--- | :--- |
| **Framework** | `.NET 6.0` · `ASP.NET Core MVC` · `Razor Views` |
| **Authentication** | `ASP.NET Core Identity` |
| **ORM & Database** | `Entity Framework Core 6` · `SQL Server` |
| **Localization & UI** | `ASP.NET Core Localization` · `Bootstrap` · `ToastNotification` |
| **Utilities** | `CsvHelper` · `Newtonsoft.Json` · `IMemoryCache` |

---

## Getting Started

### Prerequisites
- [.NET 6.0 SDK](https://dotnet.microsoft.com/download/dotnet/6.0)
- SQL Server (LocalDB or full instance)
- Visual Studio 2022 or VS Code

### Setup & Run

1. **Clone the repository:**
   ```bash
   git clone https://github.com/Hasnzidan/Blog.git
   cd Blog
   ```

2. **Configure the database connection:**
   Update the connection string in `Blog/appsettings.json` to match your SQL Server instance.

3. **Apply Entity Framework Core migrations:**
   ```bash
   dotnet ef database update --project Blog
   ```

4. **Run the application:**
   ```bash
   dotnet run --project Blog
   ```

---

## Author

**Hassan Zidan** — Software Engineer (.NET Full-Stack & AEC/BIM Developer)  
[GitHub](https://github.com/Hasnzidan) · [LinkedIn](https://linkedin.com/in/hasnzidan)
