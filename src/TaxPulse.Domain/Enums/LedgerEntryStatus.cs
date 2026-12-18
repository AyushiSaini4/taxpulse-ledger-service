namespace TaxPulse.Domain.Enums;

public enum LedgerEntryStatus
{
    Posted = 0,

    /// <summary>
    /// Entries are immutable once posted; a correction creates a new,
    /// linked Reversal entry rather than mutating history.
    /// </summary>
    Reversed = 1
}
