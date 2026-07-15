using StockManagement.Domain.Exceptions;

namespace StockManagement.Application.Exceptions;

public static class ApplicationExceptionClassifier
{
    public static bool IsBusinessRuleViolation(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception is DomainException;
    }
}
