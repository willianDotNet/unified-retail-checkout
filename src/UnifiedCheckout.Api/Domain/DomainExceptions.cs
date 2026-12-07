namespace UnifiedCheckout.Api.Domain;

/// <summary>
/// Base exception for domain invariant violations.
/// </summary>
public abstract class DomainException(string message, string code) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class EntityNotFoundException(string entity, string key)
    : DomainException($"{entity} '{key}' was not found.", "ENTITY_NOT_FOUND");

public sealed class ChannelUnavailableException(string sku, string storeId, SalesChannel channel)
    : DomainException($"SKU '{sku}' is not available for channel '{channel}' at store '{storeId}'.", "CHANNEL_UNAVAILABLE");

public sealed class InsufficientStockException(string sku, string storeId, int requested, int available)
    : DomainException(
        $"Insufficient stock for SKU '{sku}' at store '{storeId}'. Requested: {requested}, available: {available}.",
        "INSUFFICIENT_STOCK");

public sealed class ConcurrencyConflictException(string message)
    : DomainException(message, "CONCURRENCY_CONFLICT");

public sealed class InvalidReturnException(string message)
    : DomainException(message, "INVALID_RETURN");

public sealed class ValidationDomainException(string message)
    : DomainException(message, "VALIDATION_ERROR");
