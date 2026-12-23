using System.ComponentModel.DataAnnotations;

namespace BariManager.Api.Dtos;

// What the API sends OUT (to React)
public record FlatDto(
    int Id,
    string FlatNumber,
    int Floor,
    decimal MonthlyServiceCharge,
    bool IsActive);

// What the API receives IN when creating a flat
public record CreateFlatDto(
    [Required, MaxLength(10)] string FlatNumber,
    [Range(0, 200)] int Floor,
    [Range(0, 1_000_000)] decimal MonthlyServiceCharge);

// What the API receives IN when editing a flat
public record UpdateFlatDto(
    [Required, MaxLength(10)] string FlatNumber,
    [Range(0, 200)] int Floor,
    [Range(0, 1_000_000)] decimal MonthlyServiceCharge,
    bool IsActive);
