using BariManager.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Data;

// The bridge between our C# models and the PostgreSQL database
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Each DbSet = one table
    public DbSet<Flat> Flats => Set<Flat>();
    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<FlatDue> FlatDues => Set<FlatDue>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<UtilityBill> UtilityBills => Set<UtilityBill>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<OpeningBalance> OpeningBalances => Set<OpeningBalance>();

    // Rules that apply to every property of a type
    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Money: up to 12 digits, exactly 2 after the point (e.g. 1234567890.50)
        builder.Properties<decimal>().HavePrecision(12, 2);

        // Save enums as readable text ("Owner", "Bkash") instead of numbers (0, 1)
        builder.Properties<ResidentType>().HaveConversion<string>();
        builder.Properties<CollectionType>().HaveConversion<string>();
        builder.Properties<PaymentMethod>().HaveConversion<string>();
        builder.Properties<UtilityType>().HaveConversion<string>();
        builder.Properties<ExpenseCategory>().HaveConversion<string>();
    }

    // Rules for specific tables
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Two flats cannot have the same number
        modelBuilder.Entity<Flat>()
            .HasIndex(f => f.FlatNumber)
            .IsUnique();

        // A flat gets only one due per collection
        modelBuilder.Entity<FlatDue>()
            .HasIndex(d => new { d.CollectionId, d.FlatId })
            .IsUnique();

        // One bill is paid by one expense (one-to-one)
        modelBuilder.Entity<Expense>()
            .HasOne(e => e.UtilityBill)
            .WithOne(b => b.Expense)
            .HasForeignKey<Expense>(e => e.UtilityBillId);

        // Never delete money history by accident:
        // a row cannot be deleted while other rows still point to it
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
