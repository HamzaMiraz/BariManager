using System.ComponentModel.DataAnnotations;
using BariManager.Api.Models;

namespace BariManager.Api.Dtos;

// IN: create a monthly charge or a special collection
public record CreateCollectionDto(
    [Required, MaxLength(150)] string Title,
    CollectionType Type,
    [Range(1, 12)] int Month,
    [Range(2000, 2100)] int Year,
    [Range(1, 100_000_000)] decimal? TotalAmount, // required only for Special
    DateOnly DueDate);

// OUT: one row in the list of collections
public record CollectionSummaryDto(
    int Id,
    string Title,
    CollectionType Type,
    int Month,
    int Year,
    DateOnly DueDate,
    int FlatCount,
    decimal TotalDue,
    decimal TotalPaid);

// OUT: one collection with every flat's due
public record CollectionDetailDto(
    int Id,
    string Title,
    CollectionType Type,
    int Month,
    int Year,
    decimal? TotalAmount,
    DateOnly DueDate,
    List<FlatDueDto> Dues);

public record FlatDueDto(
    int Id,
    int FlatId,
    string FlatNumber,
    decimal Amount,
    decimal Paid,
    decimal Remaining,
    string Status); // "Paid", "Partial" or "Unpaid"
