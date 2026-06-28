using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using Prueba.ApiService.Models;

namespace Prueba.ApiService.Data { 

public class PruebaDbContext : DbContext
{
    public PruebaDbContext(DbContextOptions<PruebaDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<MovInv> MovInvs { get; set; }
    public DbSet<AppUser> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().ToTable("Category");
        modelBuilder.Entity<Product>().ToTable("Product");
        modelBuilder.Entity<MovInv>().ToTable("MovInv");
        modelBuilder.Entity<AppUser>().ToTable("User");
    }
}

}

