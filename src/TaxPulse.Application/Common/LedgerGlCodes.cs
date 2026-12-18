namespace TaxPulse.Application.Common;

/// <summary>Chart-of-accounts GL codes used for the balancing postings.
/// In a production deployment these would come from a per-tenant chart-of-accounts
/// configuration table rather than being hardcoded.</summary>
public static class LedgerGlCodes
{
    public const string Revenue = "4000-REVENUE";
    public const string TaxPayable = "2100-TAX-PAYABLE";
}
