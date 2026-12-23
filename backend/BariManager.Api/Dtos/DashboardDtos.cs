using System.ComponentModel.DataAnnotations;
using BariManager.Api.Models;

namespace BariManager.Api.Dtos;

// ---------- Opening balance ----------
public record OpeningBalanceDto(decimal Amount, DateOnly AsOfDate);

public record SetOpeningBalanceDto(
    [Range(-100_000_000, 100_000_000)] decimal Amount,
    DateOnly AsOfDate);

// ---------- Fund balance ----------
public record FundBalanceDto(
    decimal OpeningBalance,
    decimal TotalIn,   // all payments ever received
    decimal TotalOut,  // all expenses ever paid
    decimal Balance);  // Opening + In − Out

// ---------- Monthly report ----------
public record MonthlyReportDto(
    int Year,
    int Month,
    decimal Received,                       // payments received in this month
    decimal Spent,                          // expenses paid in this month
    List<CategoryTotalDto> SpentByCategory, // where the money went
    List<UnpaidDueDto> UnpaidDues,          // who hasn't paid this month's collections
    List<UnpaidBillDto> UnpaidBills,        // bills of this month not paid yet
    List<SalaryStatusDto> Salaries);        // was each staff member paid?

public record CategoryTotalDto(ExpenseCategory Category, decimal Total);

public record UnpaidDueDto(int FlatDueId, string FlatNumber, string CollectionTitle, decimal Amount, decimal Paid, decimal Remaining);

public record UnpaidBillDto(int Id, UtilityType Type, decimal Amount, DateOnly DueDate);

public record SalaryStatusDto(int StaffId, string Name, string Role, decimal MonthlySalary, bool IsPaid);

// ---------- Who owes money (all time) ----------
public record FlatBalanceDto(int FlatId, string FlatNumber, decimal TotalDue, decimal TotalPaid, decimal Outstanding);
