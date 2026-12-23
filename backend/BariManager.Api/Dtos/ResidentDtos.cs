using System.ComponentModel.DataAnnotations;
using BariManager.Api.Models;

namespace BariManager.Api.Dtos;

public record ResidentDto(
    int Id,
    int FlatId,
    string FlatNumber,
    string Name,
    string Phone,
    ResidentType Type,
    bool IsActive);

public record CreateResidentDto(
    int FlatId,
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(20)] string Phone,
    ResidentType Type);

public record UpdateResidentDto(
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(20)] string Phone,
    ResidentType Type,
    bool IsActive);
