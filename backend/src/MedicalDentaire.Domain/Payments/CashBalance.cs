namespace MedicalDentaire.Domain.Payments;

/// <summary>Cash drawer arithmetic: expected cash = opening float + signed movements (in > 0, out &lt; 0).</summary>
public static class CashBalance
{
    public static decimal Expected(decimal openingFloat, IEnumerable<decimal> movements) => openingFloat + movements.Sum();

    public static decimal Expected(CashSession session) => Expected(session.OpeningFloat, session.Movements.Select(m => m.Amount));

    /// <summary>Cash can only leave the drawer if it is there: the drawer never goes below zero.</summary>
    public static bool CanPayOut(CashSession session, decimal amount) => amount <= Expected(session);

    /// <summary>Counted − expected: positive = surplus, negative = shortfall.</summary>
    public static decimal Difference(decimal counted, decimal expected) => counted - expected;
}
