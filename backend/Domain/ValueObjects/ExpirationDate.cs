using StockManagement.Domain.Exceptions;

namespace StockManagement.Domain.ValueObjects;

public sealed record ExpirationDate
{
    private const int MaximumPastYears = 10;

    public ExpirationDate(DateTime value)
        : this(value, DateTime.UtcNow)
    {
    }

    public ExpirationDate(DateTime value, DateTime currentDate)
    {
        if (value == default)
        {
            throw new DomainException("A food batch expiration date is required.");
        }

        if (currentDate == default)
        {
            throw new DomainException("A current date is required to validate an expiration date.");
        }

        var normalizedValue = value.Date;
        if (normalizedValue < currentDate.Date.AddYears(-MaximumPastYears))
        {
            throw new DomainException(
                $"A food batch expiration date cannot be more than {MaximumPastYears} years in the past.");
        }

        Value = normalizedValue;
    }

    public DateTime Value { get; }

    public bool IsExpired(DateTime currentDate)
    {
        if (currentDate == default)
        {
            throw new DomainException("A current date is required to evaluate an expiration date.");
        }

        return Value < currentDate.Date;
    }

    public override string ToString() => Value.ToString("yyyy-MM-dd");
}
