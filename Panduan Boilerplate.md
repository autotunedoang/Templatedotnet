# 📘 Panduan Boilerplate — Clean Architecture .NET

## Daftar Isi

1. [Gambaran Umum](#1-gambaran-umum)
2. [Struktur Folder & Solusi](#2-struktur-folder--solusi)
3. [Rangkuman Per Layer / Project](#3-rangkuman-per-layer--project)
   - [CleanArchitecture.Domain](#31-cleanarchitecturedomain)
   - [CleanArchitecture.Application](#32-cleanarchitectureapplication)
   - [CleanArchitecture.Infrastructure](#33-cleanarchitectureinfrastructure)
   - [CleanArchitecture.WebApi](#34-cleanarchitecturewebapi)
   - [CleanArchitecture.UnitTests](#35-cleanarchitectureunittests)
4. [Dependency Flow (Aturan Referensi)](#4-dependency-flow-aturan-referensi)
5. [Langkah-Langkah Menggunakan Template](#5-langkah-langkah-menggunakan-template)
6. [Contoh: Menambah Entity Baru (Misal `Order`)](#6-contoh-menambah-entity-baru-misal-order)
7. [Konfigurasi Database](#7-konfigurasi-database)
8. [Menjalankan Aplikasi](#8-menjalankan-aplikasi)
9. [Menjalankan Unit Test](#9-menjalankan-unit-test)
10. [Tech Stack & Versi](#10-tech-stack--versi)

---

## 1. Gambaran Umum

Template ini menggunakan pola **Clean Architecture** untuk ASP.NET Core Web API dengan target **.NET 10**. Prinsip utamanya adalah **pemisahan tanggung jawab (Separation of Concerns)** antar layer, sehingga kode mudah di-maintain, di-test, dan di-scale.

**Aturan inti:**
- **Domain** adalah pusat — tidak bergantung pada layer lain. Domain ini umumnya digunakan untuk membuat model data (jika code first) atau untuk scaffold (data first) pada folder entities.
- **Application** hanya bergantung pada Domain.
- **Infrastructure** mengimplementasikan kontrak dari Domain/Application.
- **WebApi** adalah entry point yang meng-orchestrate semua layer.

---

## 2. Struktur Folder & Solusi

```
CleanArchitecture/
│
├── CleanArchitecture.sln                    # Solution file
│
├── CleanArchitecture.Domain/                # Layer 1: Domain (Inti)
│   ├── Entities/                            # Entity / Model bisnis
│   └── Interfaces/                          # Interface atau semacam types yang akan digunakan di layer repository
│
├── CleanArchitecture.Application/           # Layer 2: Application (Use Case)
│   ├── DTOs/                                # Data Transfer Objects
│   ├── Interfaces/                          # Kontrak service
│   ├── Services/                            # Implementasi business logic
│   └── Helpers/                             # Utility / helper class (opsional)
│
├── CleanArchitecture.Infrastructure/        # Layer 3: Infrastructure (Implementasi Teknis)
│   ├── Data/                                # DbContext & Factory
│   ├── Repositories/                        # Implementasi repository (EF Core)
│   └── Migrations/                          # EF Core migrations
│
├── CleanArchitecture.WebApi/                # Layer 4: Presentation (Entry Point)
│   ├── Controllers/                         # API Controllers
│   ├── Middlewares/
│   │   └── Exceptions/                      # Exception handler middleware
│   ├── Properties/                          # Launch settings
│   ├── Program.cs                           # Konfigurasi & DI registration
│   ├── appsettings.json                     # Connection string & settings
│   └── appsettings.Development.json         # Settings khusus development
│
└── CleanArchitecture.UnitTests/             # Unit Testing
    ├── Domain/                              # Test untuk entity domain
    ├── Application/                         # Test untuk service layer
    └── Infrastructure/                      # Test untuk repository layer
```

---

## 3. Rangkuman Per Layer / Project

### 3.1 CleanArchitecture.Domain

> **Tanggung jawab:** Mendefinisikan entity bisnis dan kontrak (interface) repository.
> **Tidak boleh** bergantung pada project manapun.

| Folder        | Isi                                   | Penjelasan |
|---------------|---------------------------------------|------------|
| `Entities/`   | `Product.cs`                          | Class entity dengan validasi di constructor & method `UpdateDetails()`. Property menggunakan `private set` untuk menjaga enkapsulasi. |
| `Interfaces/` | `IProductRepository.cs`                | Interface repository yang mendefinisikan operasi CRUD (`GetByIdAsync`, `GetAllAsync`, `AddAsync`, `UpdateAsync`, `DeleteAsync`). |

**Poin penting:**
- Entity memiliki **parameterless constructor** untuk keperluan EF Core.
- Validasi bisnis dilakukan di dalam entity (contoh: Name tidak boleh kosong, Price harus > 0).
- Semua method repository bersifat **async** (`Task<T>`).

**Contoh referensi file:**
```
CleanArchitecture.Domain/
├── Entities/
│   └── Product.cs              ← Entity domain dengan validasi
└── Interfaces/
    └── IProductRepository.cs   ← Kontrak repository (CRUD)
```

---

### 3.2 CleanArchitecture.Application

> **Tanggung jawab:** Business logic / use case. Menjadi jembatan antara Domain dan layer luar.
> **Hanya bergantung pada** `CleanArchitecture.Domain`.

| Folder        | Isi                                   | Penjelasan |
|---------------|---------------------------------------|------------|
| `DTOs/`       | `ProductDto.cs`                       | Berisi `ProductDto`, `CreateProductDto`, `UpdateProductDto` (menggunakan `record` untuk immutability). |
| `Interfaces/` | `IProductService.cs`                  | Kontrak service yang diekspos ke layer atas (WebApi). |
| `Services/`   | `ProductService.cs`                   | Implementasi business logic. Menerima `IProductRepository` via constructor injection, melakukan mapping Entity ↔ DTO. |
| `Helpers/`    | *(kosong)*                            | Tempat untuk utility, extension method, atau helper class. |

**Poin penting:**
- DTO menggunakan `record` (immutable) — cocok untuk transfer data.
- Service melakukan **mapping manual** dari Entity ke DTO dan sebaliknya.
- Dependency ke repository melalui **constructor injection** (interface, bukan class konkret).

**Contoh referensi file:**
```
CleanArchitecture.Application/
├── DTOs/
│   └── ProductDto.cs           ← Record: ProductDto, CreateProductDto, UpdateProductDto
├── Interfaces/
│   └── IProductService.cs      ← Kontrak service (CRUD)
├── Services/
│   └── ProductService.cs       ← Implementasi logic + mapping Entity↔DTO
└── Helpers/                    ← (kosong, siap digunakan)
```

---

### 3.3 CleanArchitecture.Infrastructure

> **Tanggung jawab:** Implementasi teknis — akses database, external service, dll.
> **Bergantung pada** `CleanArchitecture.Domain`.

| Folder          | Isi                                         | Penjelasan |
|-----------------|---------------------------------------------|------------|
| `Data/`         | `ApplicationDbContext.cs`, `ApplicationDbContextFactory.cs` | DbContext untuk EF Core dengan seed data. Factory digunakan untuk design-time migration. |
| `Repositories/` | `ProductRepository.cs`                       | Implementasi `IProductRepository` menggunakan EF Core. |
| `Migrations/`   | `*.cs`                                       | File migration EF Core (auto-generated). |

**Poin penting:**
- Menggunakan **PostgreSQL** via `Npgsql.EntityFrameworkCore.PostgreSQL`.
- `ApplicationDbContextFactory` membaca connection string dari `appsettings.json` di project WebApi (diperlukan untuk `dotnet ef migrations`).
- Seed data didefinisikan di `OnModelCreating()`.

**Contoh referensi file:**
```
CleanArchitecture.Infrastructure/
├── Data/
│   ├── ApplicationDbContext.cs          ← DbContext + Seed Data
│   └── ApplicationDbContextFactory.cs   ← Factory untuk EF Core CLI migration
├── Repositories/
│   └── ProductRepository.cs             ← Implementasi IProductRepository (EF Core)
└── Migrations/
    └── *.cs                             ← Auto-generated migrations
```

---

### 3.4 CleanArchitecture.WebApi

> **Tanggung jawab:** Entry point aplikasi — menerima HTTP request, routing, DI container, middleware.
> **Bergantung pada** `CleanArchitecture.Application` dan `CleanArchitecture.Infrastructure`.

| Folder / File       | Isi                                                     | Penjelasan |
|---------------------|---------------------------------------------------------|------------|
| `Controllers/`      | `ProductsController.cs`                                  | REST API controller dengan endpoint CRUD (`GET`, `POST`, `PUT`, `DELETE`). |
| `Middlewares/Exceptions/` | `GlobalExceptionHandler.cs`, `DatabaseExceptionHandler.cs` | Exception handler ter-registrasi via `IExceptionHandler`. Menangani error umum dan error spesifik database (PostgreSQL). |
| `Program.cs`        | —                                                        | Konfigurasi DI, DbContext, Swagger, dan middleware pipeline. |
| `appsettings.json`  | —                                                        | Connection string PostgreSQL dan konfigurasi logging. |

**Poin penting:**
- Controller hanya memanggil **IProductService** (tidak langsung ke repository).
- Exception handling menggunakan pattern `IExceptionHandler` (built-in .NET 8+), bukan middleware custom.
- `DatabaseExceptionHandler` diprioritaskan sebelum `GlobalExceptionHandler` (order registrasi menentukan prioritas).
- Swagger diaktifkan di environment Development.

**Registrasi DI di `Program.cs`:**
```csharp
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();
```

**Contoh referensi file:**
```
CleanArchitecture.WebApi/
├── Controllers/
│   └── ProductsController.cs            ← REST API (CRUD endpoints)
├── Middlewares/
│   └── Exceptions/
│       ├── DatabaseExceptionHandler.cs   ← Handle Npgsql/PostgreSQL errors
│       └── GlobalExceptionHandler.cs     ← Handle semua exception lainnya
├── Program.cs                            ← DI registration + middleware pipeline
├── appsettings.json                      ← Connection string & config
└── appsettings.Development.json          ← Config khusus development
```

---

### 3.5 CleanArchitecture.UnitTests

> **Tanggung jawab:** Unit testing untuk setiap layer.
> **Bergantung pada** semua project (Domain, Application, Infrastructure).

| Folder              | Isi                          | Penjelasan |
|---------------------|------------------------------|------------|
| `Domain/`           | `ProductTests.cs`            | Test validasi entity (constructor & edge case). Menggunakan `[Fact]` dan `[Theory]`. |
| `Application/`      | `ProductServiceTests.cs`     | Test service layer dengan **mock** repository (`Moq`). |
| `Infrastructure/`   | `ProductRepositoryTests.cs`  | Test repository menggunakan **InMemory Database**. |

**Poin penting:**
- Framework: **xUnit** + **Moq** + **EF Core InMemory**.
- Pattern test: **Arrange → Act → Assert (AAA)**.
- Setiap test `Infrastructure` menggunakan `Guid.NewGuid().ToString()` sebagai database name agar terisolasi.

**Contoh referensi file:**
```
CleanArchitecture.UnitTests/
├── Domain/
│   └── ProductTests.cs               ← Test entity validasi
├── Application/
│   └── ProductServiceTests.cs        ← Test service (mock repository)
└── Infrastructure/
    └── ProductRepositoryTests.cs     ← Test repository (InMemory DB)
```

---

## 4. Dependency Flow (Aturan Referensi)

```
┌─────────────────────────────────────────────────────────────┐
│                      WebApi (Entry Point)                   │
│        Bergantung pada: Application, Infrastructure         │
└──────────────┬──────────────────────────┬───────────────────┘
               │                          │
               ▼                          ▼
┌──────────────────────┐    ┌──────────────────────────────┐
│     Application      │    │       Infrastructure         │
│  Bergantung pada:    │    │    Bergantung pada:          │
│     Domain           │    │       Domain                 │
└──────────┬───────────┘    └──────────────┬───────────────┘
           │                               │
           ▼                               ▼
┌─────────────────────────────────────────────────────────────┐
│                     Domain (Inti / Core)                    │
│               Tidak bergantung pada siapapun                │
└─────────────────────────────────────────────────────────────┘
```

**Aturan penting:**
- Domain **TIDAK BOLEH** mereferensikan project lain.
- Application **HANYA** mereferensikan Domain.
- Infrastructure **HANYA** mereferensikan Domain.
- WebApi mereferensikan Application & Infrastructure (untuk DI wiring).

---

## 5. Langkah-Langkah Menggunakan Template

### 5.1 Clone & Rename

1. Clone/copy folder `CleanArchitecture`.
2. Rename semua project sesuai nama aplikasi baru:
   - `CleanArchitecture.Domain` → `NamaApp.Domain`
   - `CleanArchitecture.Application` → `NamaApp.Application`
   - `CleanArchitecture.Infrastructure` → `NamaApp.Infrastructure`
   - `CleanArchitecture.WebApi` → `NamaApp.WebApi`
   - `CleanArchitecture.UnitTests` → `NamaApp.UnitTests`
3. Update namespace di semua file `.cs`.
4. Update `.sln` dan `.csproj` references.

### 5.2 Konfigurasi Database

1. Buka `CleanArchitecture.WebApi/appsettings.json`.
2. Ganti connection string sesuai database tujuan:
   ```json
   "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Database=NAMA_DB;Username=USER;Password=PASS;Port=5432"
   }
   ```

### 5.3 Hapus Entity Contoh (Product)

Hapus file-file contoh berikut jika tidak diperlukan:
- `Domain/Entities/Product.cs`
- `Domain/Interfaces/IProductRepository.cs`
- `Application/DTOs/ProductDto.cs`
- `Application/Interfaces/IProductService.cs`
- `Application/Services/ProductService.cs`
- `Infrastructure/Repositories/ProductRepository.cs`
- `Infrastructure/Data/ApplicationDbContext.cs` → hapus `DbSet<Product>` dan seed data
- `WebApi/Controllers/ProductsController.cs`
- `UnitTests/Domain/ProductTests.cs`
- `UnitTests/Application/ProductServiceTests.cs`
- `UnitTests/Infrastructure/ProductRepositoryTests.cs`
- `Infrastructure/Migrations/*` → hapus semua migration lama

### 5.4 Tambah Entity Baru

Ikuti panduan di [Bagian 6](#6-contoh-menambah-entity-baru-misal-order).

---

## 6. Contoh: Menambah Entity Baru (Misal `Order`)

Berikut langkah-langkah lengkap menambahkan entity baru **per layer**:

### Step 1 — Domain

**`Domain/Entities/Order.cs`**
```csharp
namespace NamaApp.Domain.Entities
{
    public class Order
    {
        public int Id { get; set; }
        public string CustomerName { get; private set; }
        public DateTime OrderDate { get; private set; }
        public decimal TotalAmount { get; private set; }
        public Order() { }

        public Order(string customerName, DateTime orderDate, decimal totalAmount)
        {
            if (string.IsNullOrWhiteSpace(customerName))
                throw new ArgumentException("Customer name cannot be empty", nameof(customerName));
            if (totalAmount <= 0)
                throw new ArgumentException("Total must be greater than zero", nameof(totalAmount));

            CustomerName = customerName;
            OrderDate = orderDate;
            TotalAmount = totalAmount;
        }

        public void UpdateDetails(string customerName, DateTime orderDate, decimal totalAmount)
        {
            if (string.IsNullOrWhiteSpace(customerName))
                throw new ArgumentException("Customer name cannot be empty", nameof(customerName));
            if (totalAmount <= 0)
                throw new ArgumentException("Total must be greater than zero", nameof(totalAmount));

            CustomerName = customerName;
            OrderDate = orderDate;
            TotalAmount = totalAmount;
        }
    }
}
```

**`Domain/Interfaces/IOrderRepository.cs`**
```csharp
using NamaApp.Domain.Entities;

namespace NamaApp.Domain.Interfaces
{
    public interface IOrderRepository
    {
        Task<Order> GetByIdAsync(int id);
        Task<IEnumerable<Order>> GetAllAsync();
        Task<Order> AddAsync(Order order);
        Task UpdateAsync(Order order);
        Task DeleteAsync(int id);
    }
}
```

### Step 2 — Application

**`Application/DTOs/OrderDto.cs`**
```csharp
namespace NamaApp.Application.DTOs
{
    public record OrderDto(int Id, string CustomerName, DateTime OrderDate, decimal TotalAmount);
    public record CreateOrderDto(string CustomerName, DateTime OrderDate, decimal TotalAmount);
    public record UpdateOrderDto(string CustomerName, DateTime OrderDate, decimal TotalAmount);
}
```

**`Application/Interfaces/IOrderService.cs`**
```csharp
using NamaApp.Application.DTOs;

namespace NamaApp.Application.Interfaces
{
    public interface IOrderService
    {
        Task<OrderDto> GetByIdAsync(int id);
        Task<IEnumerable<OrderDto>> GetAllAsync();
        Task<OrderDto> CreateAsync(CreateOrderDto dto);
        Task UpdateAsync(int id, UpdateOrderDto dto);
        Task DeleteAsync(int id);
    }
}
```

**`Application/Services/OrderService.cs`**
```csharp
using NamaApp.Application.DTOs;
using NamaApp.Application.Interfaces;
using NamaApp.Domain.Entities;
using NamaApp.Domain.Interfaces;

namespace NamaApp.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;

        public OrderService(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task<OrderDto> GetByIdAsync(int id)
        {
            var order = await _orderRepository.GetByIdAsync(id);
            return new OrderDto(order.Id, order.CustomerName, order.OrderDate, order.TotalAmount);
        }

        public async Task<IEnumerable<OrderDto>> GetAllAsync()
        {
            var orders = await _orderRepository.GetAllAsync();
            return orders.Select(o => new OrderDto(o.Id, o.CustomerName, o.OrderDate, o.TotalAmount));
        }

        public async Task<OrderDto> CreateAsync(CreateOrderDto dto)
        {
            var order = new Order(dto.CustomerName, dto.OrderDate, dto.TotalAmount);
            var created = await _orderRepository.AddAsync(order);
            return new OrderDto(created.Id, created.CustomerName, created.OrderDate, created.TotalAmount);
        }

        public async Task UpdateAsync(int id, UpdateOrderDto dto)
        {
            var order = await _orderRepository.GetByIdAsync(id);
            order.UpdateDetails(dto.CustomerName, dto.OrderDate, dto.TotalAmount);
            await _orderRepository.UpdateAsync(order);
        }

        public async Task DeleteAsync(int id)
        {
            await _orderRepository.DeleteAsync(id);
        }
    }
}
```

### Step 3 — Infrastructure

**`Infrastructure/Repositories/OrderRepository.cs`**
```csharp
using NamaApp.Domain.Entities;
using NamaApp.Domain.Interfaces;
using NamaApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace NamaApp.Infrastructure.Repositories
{
    public class OrderRepository : IOrderRepository
    {
        private readonly ApplicationDbContext _context;

        public OrderRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Order> GetByIdAsync(int id) => await _context.Orders.FindAsync(id);
        public async Task<IEnumerable<Order>> GetAllAsync() => await _context.Orders.ToListAsync();

        public async Task<Order> AddAsync(Order order)
        {
            await _context.Orders.AddAsync(order);
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task UpdateAsync(Order order)
        {
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var order = await GetByIdAsync(id);
            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();
        }
    }
}
```

**Tambahkan `DbSet` di `ApplicationDbContext.cs`:**
```csharp
public DbSet<Order> Orders { get; set; }
```

### Step 4 — WebApi

**`WebApi/Controllers/OrdersController.cs`**
```csharp
using NamaApp.Application.DTOs;
using NamaApp.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace NamaApp.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetAll()
        {
            var orders = await _orderService.GetAllAsync();
            return Ok(orders);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<OrderDto>> GetById(int id)
        {
            var order = await _orderService.GetByIdAsync(id);
            return Ok(order);
        }

        [HttpPost]
        public async Task<ActionResult<OrderDto>> Create(CreateOrderDto dto)
        {
            var order = await _orderService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, UpdateOrderDto dto)
        {
            await _orderService.UpdateAsync(id, dto);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _orderService.DeleteAsync(id);
            return NoContent();
        }
    }
}
```

**Daftarkan DI di `Program.cs`:**
```csharp
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();
```

### Step 5 — Migration

```bash
cd CleanArchitecture.Infrastructure
dotnet ef migrations add AddOrderEntity --startup-project ../CleanArchitecture.WebApi
dotnet ef database update --startup-project ../CleanArchitecture.WebApi
```

### Step 6 — Unit Tests

Buat test sesuai pola yang sudah ada:
- `UnitTests/Domain/OrderTests.cs` → test validasi entity
- `UnitTests/Application/OrderServiceTests.cs` → test service dengan mock
- `UnitTests/Infrastructure/OrderRepositoryTests.cs` → test repository dengan InMemory DB

---

## 7. Konfigurasi Database

Template ini menggunakan **PostgreSQL**. Connection string ada di `appsettings.json`:

```json
"ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=db_name;Username=user;Password=pass;Port=5432"
}
```

**Untuk mengganti ke database lain (misal SQL Server):**
1. Ganti package NuGet di `Infrastructure.csproj`:
   - Hapus `Npgsql.EntityFrameworkCore.PostgreSQL`
   - Tambah `Microsoft.EntityFrameworkCore.SqlServer`
2. Ganti `UseNpgsql()` menjadi `UseSqlServer()` di `Program.cs` dan `ApplicationDbContextFactory.cs`.
3. Update connection string format.
4. Update `DatabaseExceptionHandler` sesuai exception database yang digunakan.

---

## 8. Menjalankan Aplikasi

```bash
# Dari root folder CleanArchitecture/
cd CleanArchitecture.WebApi

# Jalankan aplikasi
dotnet run

# Atau dengan hot reload
dotnet watch run
```

Swagger UI tersedia di: `https://localhost:{port}/swagger`

---

## 9. Menjalankan Unit Test

```bash
# Dari root folder CleanArchitecture/
dotnet test

# Atau jalankan dari folder test saja
cd CleanArchitecture.UnitTests
dotnet test
```

---

## 10. Tech Stack & Versi

| Komponen              | Teknologi / Package                              | Versi    |
|-----------------------|--------------------------------------------------|----------|
| Framework             | .NET                                             | 10.0     |
| Web Framework         | ASP.NET Core Web API                             | 10.0     |
| ORM                   | Entity Framework Core                            | 10.0.3   |
| Database              | PostgreSQL (via Npgsql)                           | 10.0.0   |
| API Documentation     | Swagger / Swashbuckle                            | 10.1.4   |
| Testing Framework     | xUnit                                            | 2.9.3    |
| Mocking Library       | Moq                                              | 4.20.72  |
| Test Coverage         | Coverlet                                         | 8.0.0    |
| InMemory DB (Test)    | Microsoft.EntityFrameworkCore.InMemory            | 10.0.3   |

---

## Checklist Menambah Fitur Baru

Gunakan checklist ini setiap kali menambah entity/fitur baru:

- [ ] **Domain** — Buat `Entity` di `Entities/`
- [ ] **Domain** — Buat `IRepository` di `Interfaces/`
- [ ] **Application** — Buat DTO (`record`) di `DTOs/`
- [ ] **Application** — Buat `IService` di `Interfaces/`
- [ ] **Application** — Buat `Service` di `Services/`
- [ ] **Infrastructure** — Buat `Repository` di `Repositories/`
- [ ] **Infrastructure** — Tambah `DbSet<Entity>` di `ApplicationDbContext`
- [ ] **Infrastructure** — Jalankan `dotnet ef migrations add`
- [ ] **WebApi** — Buat `Controller` di `Controllers/`
- [ ] **WebApi** — Registrasi DI di `Program.cs`
- [ ] **UnitTests** — Buat test untuk Domain, Application, dan Infrastructure
