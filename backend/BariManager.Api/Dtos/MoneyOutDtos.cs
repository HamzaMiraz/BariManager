using System.ComponentModel.DataAnnotations;
using BariManager.Api.Models;

namespace BariManager.Api.Dtos;

// ---------- Staff ----------
public record StaffDto(int Id, string Name, string Role, string Phone, decimal MonthlySalary, bool IsActive);

public record CreateStaffDto(
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(50)] string Role,
    [Required, MaxLength(20)] string Phone,
    [Range(0, 10_000_000)] decimal MonthlySalary);

public record UpdateStaffDto(
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(50)] string Role,
    [Required, MaxLength(20)] string Phone,
    [Range(0, 10_000_000)] decimal MonthlySalary,
    bool IsActive);

// ---------- Utility bills ----------
public record UtilityBillDto(
    int Id, UtilityType Type, int Month, int Year, decimal Amount, DateOnly DueDate,
    bool IsPaid, int? ExpenseId, DateOnly? PaidDate);

public record CreateUtilityBillDto(
    UtilityType Type,
    [Range(1, 12)] int Month,
    [Range(2000, 2100)] int Year,
    [Range(0.01, 100_000_000)] decimal Amount,
    DateOnly DueDate);

public record PayUtilityBillDto(DateOnly PaidDate);

// ---------- Expenses ----------
public record ExpenseDto(
    int Id, ExpenseCategory Category, string Description, decimal Amount, DateOnly Date,
    int Month, int Year, int? StaffId, string? StaffName, int? UtilityBillId);

public record CreateExpenseDto(
    ExpenseCategory Category,
    [Required, MaxLength(200)] string Description,
    [Range(0.01, 100_000_000)] decimal Amount,
    DateOnly Date,
    [Range(1, 12)] int Month,
    [Range(2000, 2100)] int Year,
    int? StaffId); // required when Category = Salary
