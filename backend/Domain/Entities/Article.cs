using StockManagement.Domain.Enums;
using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Entities;

public abstract class Article
{
    private readonly List<StockMovement> _stockMovements = [];
    private readonly IReadOnlyCollection<StockMovement> _stockMovementsView;

    protected Article(Ean13 ean13, string name, Money priceHt)
    {
        if (ean13 is null)
        {
            throw new DomainException("An article must have an EAN-13.");
        }

        Ean13 = ean13;
        PriceHt = priceHt
            ?? throw new DomainException("An article price excluding VAT is required.");
        UpdateCommonDetails(name, priceHt);
        _stockMovementsView = _stockMovements.AsReadOnly();
    }

    public Ean13 Ean13 { get; }

    public string Name { get; private set; } = string.Empty;

    public Money PriceHt { get; private set; }

    public IReadOnlyCollection<StockMovement> StockMovements => _stockMovementsView;

    public void AddProvisioning(int quantity)
    {
        EnsureStrictlyPositive(quantity, "A provisioning quantity must be greater than zero.");

        if (quantity > int.MaxValue - CalculateCurrentStock())
        {
            throw new DomainException("The provisioning would exceed the maximum supported stock.");
        }

        AddMovement(MovementType.Provisioning, quantity);
    }

    public void RecordSale(int quantity)
    {
        EnsureStrictlyPositive(quantity, "A sale quantity must be greater than zero.");

        if (quantity > CalculateSellableStock())
        {
            throw new DomainException("A sale cannot exceed the sellable stock.");
        }

        AddMovement(MovementType.Sale, quantity);
    }

    public void PerformInventory(int countedQuantity)
    {
        if (countedQuantity < 0)
        {
            throw new DomainException("An inventory quantity cannot be negative.");
        }

        AddMovement(MovementType.InventoryAdjustment, countedQuantity);
    }

    public int CalculateCurrentStock()
    {
        var currentStock = 0;

        foreach (var movement in _stockMovements)
        {
            currentStock = movement.Type switch
            {
                MovementType.Provisioning => currentStock + movement.Quantity,
                MovementType.Sale => currentStock - movement.Quantity,
                MovementType.InventoryAdjustment => movement.Quantity,
                _ => throw new DomainException("The stock history contains an unknown movement type.")
            };
        }

        return currentStock;
    }

    public abstract int CalculateSellableStock();

    public abstract Money CalculatePriceTtc();

    protected void UpdateCommonDetails(string name, Money priceHt)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("An article name cannot be empty.");
        }

        if (priceHt is null)
        {
            throw new DomainException("An article price excluding VAT is required.");
        }

        Name = name.Trim();
        PriceHt = priceHt;
    }

    protected Money ApplyVat(VatRate vatRate) => PriceHt.AddVat(vatRate);

    private void AddMovement(MovementType type, int quantity)
    {
        _stockMovements.Add(new StockMovement(type, quantity, DateTimeOffset.UtcNow));
    }

    private static void EnsureStrictlyPositive(int quantity, string errorMessage)
    {
        if (quantity <= 0)
        {
            throw new DomainException(errorMessage);
        }
    }
}
