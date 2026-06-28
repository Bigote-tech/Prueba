using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Prueba.ApiService.Data;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var jwtKey = builder.Configuration["Jwt:Key"]!;
var jwtIssuer = builder.Configuration["Jwt:Issuer"]!;
var jwtAudience = builder.Configuration["Jwt:Audience"]!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

/* AUTH */

app.MapPost("/api/auth/login", async (
    LoginDto dto,
    InventoryDbContext db,
    IConfiguration config) =>
{
    var user = await db.Users
        .FirstOrDefaultAsync(u =>
            u.NombreUsuario == dto.NombreUsuario &&
            u.Contrasena == dto.Contrasena &&
            u.Estado == "Activo");

    if (user == null)
        return Results.Unauthorized();

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.NombreUsuario)
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: config["Jwt:Issuer"],
        audience: config["Jwt:Audience"],
        claims: claims,
        expires: DateTime.Now.AddHours(2),
        signingCredentials: credentials
    );

    return Results.Ok(new
    {
        mensaje = "Inicio de sesión correcto",
        token = new JwtSecurityTokenHandler().WriteToken(token)
    });
});

/* CATEGORY CRUD */

app.MapGet("/api/categories", async (InventoryDbContext db) =>
{
    var categories = await db.Categories.ToListAsync();
    return Results.Ok(categories);
});

app.MapGet("/api/categories/{id:int}", async (int id, InventoryDbContext db) =>
{
    var category = await db.Categories.FindAsync(id);

    if (category == null)
        return Results.NotFound("Categoría no encontrada.");

    return Results.Ok(category);
});

app.MapPost("/api/categories", async (CategoryCreateDto dto, InventoryDbContext db) =>
{
    var category = new Category
    {
        Nombre = dto.Nombre,
        Estado = dto.Estado
    };

    db.Categories.Add(category);
    await db.SaveChangesAsync();

    return Results.Created($"/api/categories/{category.Id}", category);
});

app.MapPut("/api/categories/{id:int}", async (
    int id,
    CategoryUpdateDto dto,
    InventoryDbContext db) =>
{
    var category = await db.Categories.FindAsync(id);

    if (category == null)
        return Results.NotFound("Categoría no encontrada.");

    category.Nombre = dto.Nombre;
    category.Estado = dto.Estado;

    await db.SaveChangesAsync();

    return Results.Ok(category);
});

app.MapDelete("/api/categories/{id:int}", async (int id, InventoryDbContext db) =>
{
    var category = await db.Categories.FindAsync(id);

    if (category == null)
        return Results.NotFound("Categoría no encontrada.");

    var hasProducts = await db.Products.AnyAsync(p => p.IdCategoria == id);

    if (hasProducts)
        return Results.BadRequest("No se puede eliminar una categoría que tiene productos.");

    db.Categories.Remove(category);
    await db.SaveChangesAsync();

    return Results.Ok("Categoría eliminada correctamente.");
});

/* CRUD + LISTADO */

app.MapGet("/api/products", async (
    string? search,
    int? categoryId,
    string? estado,
    int page,
    int pageSize,
    string? sortBy,
    string? sortDir,
    InventoryDbContext db) =>
{
    if (page <= 0) page = 1;
    if (pageSize <= 0) pageSize = 10;

    var query = db.Products
        .Include(p => p.Categoria)
        .AsQueryable();

    if (!string.IsNullOrWhiteSpace(search))
        query = query.Where(p => p.Nombre.Contains(search));

    if (categoryId.HasValue)
        query = query.Where(p => p.IdCategoria == categoryId.Value);

    if (!string.IsNullOrWhiteSpace(estado))
        query = query.Where(p => p.Estado == estado);

    var total = await query.CountAsync();

    var desc = sortDir?.ToLower() == "desc";

    query = sortBy?.ToLower() switch
    {
        "codigo" => desc ? query.OrderByDescending(p => p.Codigo) : query.OrderBy(p => p.Codigo),
        "precio" => desc ? query.OrderByDescending(p => p.Precio) : query.OrderBy(p => p.Precio),
        "fecha" => desc ? query.OrderByDescending(p => p.FechaCreacion) : query.OrderBy(p => p.FechaCreacion),
        _ => desc ? query.OrderByDescending(p => p.Nombre) : query.OrderBy(p => p.Nombre)
    };

    var products = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(p => new
        {
            p.Id,
            p.Codigo,
            p.Nombre,
            Categoria = p.Categoria!.Nombre,
            p.Precio,
            p.Estado,
            p.FechaCreacion
        })
        .ToListAsync();

    return Results.Ok(new
    {
        pagina = page,
        tamanoPagina = pageSize,
        totalRegistros = total,
        totalPaginas = (int)Math.Ceiling(total / (double)pageSize),
        datos = products
    });
});

app.MapGet("/api/products/{id:int}", async (int id, InventoryDbContext db) =>
{
    var product = await db.Products
        .Include(p => p.Categoria)
        .FirstOrDefaultAsync(p => p.Id == id);

    if (product == null)
        return Results.NotFound("Producto no encontrado.");

    return Results.Ok(product);
});

app.MapPost("/api/products", async (ProductCreateDto dto, InventoryDbContext db) =>
{
    var category = await db.Categories.FindAsync(dto.IdCategoria);

    if (category == null)
        return Results.BadRequest("La categoría no existe.");

    var codeExists = await db.Products.AnyAsync(p => p.Codigo == dto.Codigo);

    if (codeExists)
        return Results.BadRequest("Ya existe un producto con ese código.");

    var product = new Product
    {
        Codigo = dto.Codigo,
        Nombre = dto.Nombre,
        IdCategoria = dto.IdCategoria,
        Precio = dto.Precio,
        Estado = dto.Estado,
        FechaCreacion = DateTime.Now
    };

    db.Products.Add(product);
    await db.SaveChangesAsync();

    return Results.Created($"/api/products/{product.Id}", product);
});

app.MapPut("/api/products/{id:int}", async (
    int id,
    ProductUpdateDto dto,
    InventoryDbContext db) =>
{
    var product = await db.Products.FindAsync(id);

    if (product == null)
        return Results.NotFound("Producto no encontrado.");

    var category = await db.Categories.FindAsync(dto.IdCategoria);

    if (category == null)
        return Results.BadRequest("La categoría no existe.");

    product.Nombre = dto.Nombre;
    product.IdCategoria = dto.IdCategoria;
    product.Precio = dto.Precio;
    product.Estado = dto.Estado;

    await db.SaveChangesAsync();

    return Results.Ok(product);
});

app.MapDelete("/api/products/{id:int}", async (int id, InventoryDbContext db) =>
{
    var product = await db.Products.FindAsync(id);

    if (product == null)
        return Results.NotFound("Producto no encontrado.");

    var hasMovements = await db.Movimientos.AnyAsync(m => m.IdProducto == id);

    if (hasMovements)
        return Results.BadRequest("No se puede eliminar un producto con movimientos de inventario.");

    db.Products.Remove(product);
    await db.SaveChangesAsync();

    return Results.Ok("Producto eliminado correctamente.");
});

/* ACTIVAR / DESACTIVAR PRODUCTO */

app.MapPut("/api/products/{id:int}/activate", async (int id, InventoryDbContext db) =>
{
    var product = await db.Products
        .Include(p => p.Categoria)
        .FirstOrDefaultAsync(p => p.Id == id);

    if (product == null)
        return Results.NotFound("Producto no encontrado.");

    if (product.Categoria!.Estado != "Activo")
        return Results.BadRequest("No se puede activar un producto de una categoría inactiva.");

    product.Estado = "Activo";
    await db.SaveChangesAsync();

    return Results.Ok("Producto activado correctamente.");
});

app.MapPut("/api/products/{id:int}/deactivate", async (int id, InventoryDbContext db) =>
{
    var product = await db.Products.FindAsync(id);

    if (product == null)
        return Results.NotFound("Producto no encontrado.");

    var stock = await GetStock(db, id);

    if (stock > 0)
        return Results.BadRequest("No se puede desactivar un producto que todavía tiene stock.");

    product.Estado = "Inactivo";
    await db.SaveChangesAsync();

    return Results.Ok("Producto desactivado correctamente.");
});

/* INVENTARIO */

app.MapPost("/api/inventory/movements", async (
    MovementCreateDto dto,
    InventoryDbContext db) =>
{
    if (dto.Cantidad <= 0)
        return Results.BadRequest("La cantidad debe ser mayor a 0.");

    if (dto.Tipo != "Entrada" && dto.Tipo != "Salida")
        return Results.BadRequest("El tipo debe ser Entrada o Salida.");

    var product = await db.Products.FindAsync(dto.IdProducto);

    if (product == null)
        return Results.BadRequest("El producto no existe.");

    if (product.Estado != "Activo")
        return Results.BadRequest("No se pueden registrar movimientos para productos inactivos.");

    var stockActual = await GetStock(db, dto.IdProducto);

    if (dto.Tipo == "Salida" && stockActual - dto.Cantidad < 0)
        return Results.BadRequest("La salida no puede dejar el stock en negativo.");

    var movement = new MovInv
    {
        IdProducto = dto.IdProducto,
        Tipo = dto.Tipo,
        Cantidad = dto.Cantidad,
        Fecha = DateTime.Now,
        Referencia = dto.Referencia
    };

    db.Movimientos.Add(movement);
    await db.SaveChangesAsync();

    var nuevoStock = await GetStock(db, dto.IdProducto);

    return Results.Ok(new
    {
        mensaje = "Movimiento registrado correctamente.",
        movimiento = movement,
        stockActual = nuevoStock
    });
});

app.MapGet("/api/inventory/kardex/{productId:int}", async (
    int productId,
    InventoryDbContext db) =>
{
    var product = await db.Products.FindAsync(productId);

    if (product == null)
        return Results.NotFound("Producto no encontrado.");

    var movimientos = await db.Movimientos
        .Where(m => m.IdProducto == productId)
        .OrderBy(m => m.Fecha)
        .ThenBy(m => m.Id)
        .ToListAsync();

    int saldo = 0;
    int totalEntradas = 0;
    int totalSalidas = 0;

    var kardex = new List<object>();

    foreach (var m in movimientos)
    {
        int entrada = m.Tipo == "Entrada" ? m.Cantidad : 0;
        int salida = m.Tipo == "Salida" ? m.Cantidad : 0;

        totalEntradas += entrada;
        totalSalidas += salida;

        saldo += entrada;
        saldo -= salida;

        kardex.Add(new
        {
            m.Id,
            m.Fecha,
            m.Tipo,
            Entrada = entrada,
            Salida = salida,
            Saldo = saldo,
            m.Referencia
        });
    }

    return Results.Ok(new
    {
        producto = product.Nombre,
        historial = kardex,
        resumen = new
        {
            totalEntradas,
            totalSalidas,
            stockFinal = saldo
        }
    });
});

app.MapGet("/api/inventory/stock", async (
    int? categoryId,
    int? threshold,
    bool belowThresholdOnly,
    InventoryDbContext db) =>
{
    var query = db.Products
        .Include(p => p.Categoria)
        .AsQueryable();

    if (categoryId.HasValue)
        query = query.Where(p => p.IdCategoria == categoryId.Value);

    var stockQuery = query.Select(p => new
    {
        p.Id,
        p.Codigo,
        p.Nombre,
        Categoria = p.Categoria!.Nombre,
        p.Estado,
        Stock = p.Movimientos.Sum(m =>
            m.Tipo == "Entrada" ? (int?)m.Cantidad : (int?)(-m.Cantidad)) ?? 0
    });

    if (belowThresholdOnly && threshold.HasValue)
        stockQuery = stockQuery.Where(x => x.Stock < threshold.Value);

    var result = await stockQuery.ToListAsync();

    return Results.Ok(result);
});

//app.MapGet("/", () => "API REST de Inventario funcionando correctamente");

app.Run();

/* CALCULAR STOCK */

static async Task<int> GetStock(InventoryDbContext db, int productId)
{
    return await db.Movimientos
        .Where(m => m.IdProducto == productId)
        .SumAsync(m => m.Tipo == "Entrada"
            ? (int?)m.Cantidad
            : (int?)(-m.Cantidad)) ?? 0;
}

/* DB CONTEXT */

public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<MovInv> Movimientos => Set<MovInv>();
    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Category");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Nombre).HasMaxLength(50).IsRequired();
            entity.Property(c => c.Estado).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Product");
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.Codigo).IsUnique();

            entity.Property(p => p.Codigo).HasMaxLength(30).IsRequired();
            entity.Property(p => p.Nombre).HasMaxLength(50).IsRequired();
            entity.Property(p => p.Precio).HasColumnType("decimal(10,2)");
            entity.Property(p => p.Estado).HasMaxLength(30).IsRequired();
            entity.Property(p => p.FechaCreacion).HasDefaultValueSql("GETDATE()");

            entity.HasOne(p => p.Categoria)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.IdCategoria);
        });

        modelBuilder.Entity<MovInv>(entity =>
        {
            entity.ToTable("MovInv", table =>
            {
                table.HasCheckConstraint("CK_MovInv_Tipo", "Tipo IN ('Entrada','Salida')");
                table.HasCheckConstraint("CK_MovInv_Cantidad", "Cantidad > 0");
            });

            entity.HasKey(m => m.Id);
            entity.Property(m => m.Tipo).HasMaxLength(20).IsRequired();
            entity.Property(m => m.Fecha).HasDefaultValueSql("GETDATE()");
            entity.Property(m => m.Referencia).HasMaxLength(100);

            entity.HasOne(m => m.Producto)
                .WithMany(p => p.Movimientos)
                .HasForeignKey(m => m.IdProducto);
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("User");
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.NombreUsuario).IsUnique();

            entity.Property(u => u.NombreUsuario).HasMaxLength(50).IsRequired();
            entity.Property(u => u.Contrasena).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Nombre).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Correo).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Estado).HasMaxLength(30).IsRequired();
        });
    }
}

/* MODELOS */

public class Category
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = "Activo";

    public List<Product> Products { get; set; } = new();
}

public class Product
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int IdCategoria { get; set; }
    public decimal Precio { get; set; }
    public string Estado { get; set; } = "Activo";
    public DateTime FechaCreacion { get; set; } = DateTime.Now;

    public Category? Categoria { get; set; }
    public List<MovInv> Movimientos { get; set; } = new();
}

public class MovInv
{
    public int Id { get; set; }
    public int IdProducto { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now;
    public string? Referencia { get; set; }

    public Product? Producto { get; set; }
}

public class AppUser
{
    public int Id { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string Contrasena { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Estado { get; set; } = "Activo";
}

/* DTOS */

public record LoginDto(
    string NombreUsuario,
    string Contrasena
);

public record CategoryCreateDto(
    string Nombre,
    string Estado
);

public record CategoryUpdateDto(
    string Nombre,
    string Estado
);

public record ProductCreateDto(
    string Codigo,
    string Nombre,
    int IdCategoria,
    decimal Precio,
    string Estado
);

public record ProductUpdateDto(
    string Nombre,
    int IdCategoria,
    decimal Precio,
    string Estado
);

public record MovementCreateDto(
    int IdProducto,
    string Tipo,
    int Cantidad,
    string? Referencia
);