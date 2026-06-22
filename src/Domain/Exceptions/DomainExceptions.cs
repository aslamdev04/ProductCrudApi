namespace ProductApi.Domain.Exceptions;

/// <summary>
/// Base type for exceptions that originate from domain/business rule violations.
/// Caught centrally by the API's error handling middleware and translated into
/// a consistent JSON error response.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}

/// <summary>
/// Thrown when a requested entity does not exist.
/// </summary>
public class NotFoundException : DomainException
{
    public NotFoundException(string entityName, object key)
        : base($"{entityName} with id '{key}' was not found.") { }
}

/// <summary>
/// Thrown when a request fails business validation rules
/// (distinct from input/model validation, which is handled by FluentValidation).
/// </summary>
public class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message) : base(message) { }
}
