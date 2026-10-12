namespace BusinessManagement.SharedKernel.Domain;

/// <summary>
/// Quantity value object for inventory and transaction lines.
/// Tracks amount and unit of measure.
/// Supports decimal quantities for weight-based products (KG/MT).
/// </summary>
public sealed class Quantity : ValueObject
{
    public decimal Amount { get; }
    public string UnitCode { get; }

    public Quantity(decimal amount, string unitCode)
    {
        if (string.IsNullOrWhiteSpace(unitCode))
            throw new ArgumentException("Unit code cannot be empty.", nameof(unitCode));

        Amount = amount;
        UnitCode = unitCode.ToUpperInvariant();
    }

    public static Quantity Of(decimal amount, string unitCode) => new(amount, unitCode);
    public static Quantity Zero(string unitCode) => new(0m, unitCode);

    public Quantity Add(Quantity other)
    {
        EnsureSameUnit(other);
        return new Quantity(Amount + other.Amount, UnitCode);
    }

    public Quantity Subtract(Quantity other)
    {
        EnsureSameUnit(other);
        return new Quantity(Amount - other.Amount, UnitCode);
    }

    public bool IsZero => Amount == 0m;
    public bool IsPositive => Amount > 0m;
    public bool IsNegative => Amount < 0m;

    public static Quantity operator +(Quantity left, Quantity right) => left.Add(right);
    public static Quantity operator -(Quantity left, Quantity right) => left.Subtract(right);

    private void EnsureSameUnit(Quantity other)
    {
        if (UnitCode != other.UnitCode)
            throw new InvalidOperationException(
                $"Cannot operate on quantities with different units: {UnitCode} and {other.UnitCode}.");
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return UnitCode;
    }

    public override string ToString() => $"{Amount:F4} {UnitCode}";
}
