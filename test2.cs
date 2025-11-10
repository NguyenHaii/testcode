===============================
📦 LỆNH CÀI PACKAGE (CHẠY 1 LẦN)
===============================
dotnet new webapi -n WebApp
cd WebApp

dotnet add package Microsoft.EntityFrameworkCore --version 6.0.21
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 6.0.21
dotnet add package Microsoft.EntityFrameworkCore.Tools --version 6.0.21


dotnet tool install --global dotnet-ef

// ⚙️ Bước 1: Tạo CSDL trước trong SQL Server (dùng Visual Studio hoặc SSMS)
// -------------------------------------------------
// CREATE DATABASE DBFirstTemplateDB;
// GO
// USE DBFirstTemplateDB;
// GO
// CREATE TABLE Categories (
//     CategoryId INT IDENTITY(1,1) PRIMARY KEY,
//     Name NVARCHAR(100) NOT NULL,
//     Description NVARCHAR(300)
// );
// CREATE TABLE Items (
//     ItemId INT IDENTITY(1,1) PRIMARY KEY,
//     Name NVARCHAR(150) NOT NULL,
//     Type NVARCHAR(100),
//     Value DECIMAL(18,2),
//     CategoryId INT FOREIGN KEY REFERENCES Categories(CategoryId) ON DELETE CASCADE
// );
// -------------------------------------------------

// ⚙️ Bước 2: Sinh code từ database
dotnet ef dbcontext scaffold "Server=(localdb)\\MSSQLLocalDB;Database=DBFirstTemplateDB;Trusted_Connection=True;TrustServerCertificate=True;" Microsoft.EntityFrameworkCore.SqlServer -o Models

// ⚙️ Bước 3: Tạo Controller (Web API CRUD)
dotnet add package Microsoft.VisualStudio.Web.CodeGeneration.Design
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet tool install --global dotnet-aspnet-codegenerator

dotnet aspnet-codegenerator controller -name CategoriesController -api -m Category -dc DBFirstTemplateDBContext -outDir Controllers
dotnet aspnet-codegenerator controller -name ItemsController -api -m Item -dc DBFirstTemplateDBContext -outDir Controllers

dotnet run

=========================================
📁 CÁC FILE CODE CỦA DỰ ÁN "WebApp"
=========================================


//////////////////////////////////////////////////////
// 📄 Program.cs
//////////////////////////////////////////////////////
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using WebApp.Models;

var builder = WebApplication.CreateBuilder(args);

// 1️⃣ Thêm DbContext (SQL Server LocalDB)
builder.Services.AddDbContext<DBFirstTemplateDBContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2️⃣ Thêm Controller và xử lý vòng lặp JSON
builder.Services.AddControllers()
    .AddJsonOptions(x => x.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

// 3️⃣ Thêm Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// 4️⃣ Cấu hình Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "WebApp API v1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();



//////////////////////////////////////////////////////
// 📄 appsettings.json
//////////////////////////////////////////////////////
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=DBFirstTemplateDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}



//////////////////////////////////////////////////////
// 📄 Models/Category.cs (Sinh tự động từ database)
//////////////////////////////////////////////////////
using System;
using System.Collections.Generic;

namespace WebApp.Models
{
    public partial class Category
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }

        public virtual ICollection<Item> Items { get; set; } = new List<Item>();
    }
}



//////////////////////////////////////////////////////
// 📄 Models/Item.cs (Sinh tự động từ database)
//////////////////////////////////////////////////////
using System;
using System.Collections.Generic;

namespace WebApp.Models
{
    public partial class Item
    {
        public int ItemId { get; set; }
        public string Name { get; set; } = null!;
        public string? Type { get; set; }
        public decimal? Value { get; set; }
        public int CategoryId { get; set; }

        public virtual Category Category { get; set; } = null!;
    }
}



//////////////////////////////////////////////////////
// 📄 Models/DBFirstTemplateDBContext.cs (Sinh tự động)
//////////////////////////////////////////////////////
using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace WebApp.Models
{
    public partial class DBFirstTemplateDBContext : DbContext
    {
        public DBFirstTemplateDBContext()
        {
        }

        public DBFirstTemplateDBContext(DbContextOptions<DBFirstTemplateDBContext> options)
            : base(options)
        {
        }

        public virtual DbSet<Category> Categories { get; set; }
        public virtual DbSet<Item> Items { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
            => optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=DBFirstTemplateDB;Trusted_Connection=True;TrustServerCertificate=True;");

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Category>(entity =>
            {
                entity.HasKey(e => e.CategoryId);
                entity.Property(e => e.Name).HasMaxLength(100);
                entity.Property(e => e.Description).HasMaxLength(300);
            });

            modelBuilder.Entity<Item>(entity =>
            {
                entity.HasKey(e => e.ItemId);
                entity.Property(e => e.Name).HasMaxLength(150);
                entity.Property(e => e.Type).HasMaxLength(100);
                entity.Property(e => e.Value).HasColumnType("decimal(18, 2)");

                entity.HasOne(d => d.Category)
                    .WithMany(p => p.Items)
                    .HasForeignKey(d => d.CategoryId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}



//////////////////////////////////////////////////////
// 📄 Controllers/CategoriesController.cs
//////////////////////////////////////////////////////
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApp.Models;

namespace WebApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly DBFirstTemplateDBContext _context;

        public CategoriesController(DBFirstTemplateDBContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Category>>> GetCategories()
        {
            return await _context.Categories.Include(c => c.Items).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Category>> GetCategory(int id)
        {
            var category = await _context.Categories.Include(c => c.Items)
                                                    .FirstOrDefaultAsync(c => c.CategoryId == id);
            if (category == null)
                return NotFound();

            return category;
        }

        [HttpPost]
        public async Task<ActionResult<Category>> PostCategory(Category category)
        {
            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCategory), new { id = category.CategoryId }, category);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutCategory(int id, Category category)
        {
            if (id != category.CategoryId)
                return BadRequest();

            _context.Entry(category).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
                return NotFound();

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}



//////////////////////////////////////////////////////
// 📄 Controllers/ItemsController.cs
//////////////////////////////////////////////////////
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApp.Models;

namespace WebApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ItemsController : ControllerBase
    {
        private readonly DBFirstTemplateDBContext _context;

        public ItemsController(DBFirstTemplateDBContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Item>>> GetItems()
        {
            return await _context.Items.Include(i => i.Category).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Item>> GetItem(int id)
        {
            var item = await _context.Items.Include(i => i.Category)
                                           .FirstOrDefaultAsync(i => i.ItemId == id);
            if (item == null)
                return NotFound();

            return item;
        }

        [HttpPost]
        public async Task<ActionResult<Item>> PostItem(Item item)
        {
            _context.Items.Add(item);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetItem), new { id = item.ItemId }, item);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutItem(int id, Item item)
        {
            if (id != item.ItemId)
                return BadRequest();

            _context.Entry(item).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteItem(int id)
        {
            var item = await _context.Items.FindAsync(id);
            if (item == null)
                return NotFound();

            _context.Items.Remove(item);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
