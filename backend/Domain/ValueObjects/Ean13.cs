using StockManagement.Domain.Exceptions;

namespace StockManagement.Domain.ValueObjects;

public sealed record Ean13
{
    public Ean13(string value)
    {
        if (string.IsNullOrEmpty(value) ||
            value.Length != 13 ||
            value.Any(character => character is < '0' or > '9'))
        {
            throw new DomainException("An EAN-13 must contain exactly 13 digits.");
        }

        Value = value;
    }

    public string Value { get; }

    public override string ToString() => Value;
}
