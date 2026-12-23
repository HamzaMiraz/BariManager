using System.ComponentModel.DataAnnotations;
using BariManager.Api.Models;

namespace BariManager.Api.Dtos;

public record PaymentDto(
    int Id,
    int FlatDueId,
    string FlatNumber,
    string CollectionTitle,
    decimal Amount,
    DateOnly PaidDate,
    PaymentMethod Method,
    string? Note);

public record CreatePaymentDto(
    int FlatDueId,
    [Range(0.01, 100_000_000)] decimal Amount,
    DateOnly PaidDate,
    PaymentMethod Method,
    [MaxLength(200)] string? Note);
