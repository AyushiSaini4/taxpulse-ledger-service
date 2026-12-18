namespace TaxPulse.Domain.Enums;

/// <summary>
/// Individual components that can make up a jurisdiction's split tax rate.
/// A single invoice line may be taxed by several components simultaneously
/// (e.g. an intra-state Indian supply carries both CGST and SGST; an
/// inter-state supply carries IGST only; a US destination state may levy
/// state + county + city + special-district rates, modelled generically
/// as State/County/City/Special; EU-style flows use Vat/UseTax).
/// </summary>
public enum TaxComponentType
{
    Vat = 0,
    UseTax = 1,
    Cgst = 2,
    Sgst = 3,
    Igst = 4,
    State = 5,
    County = 6,
    City = 7,
    Special = 8
}
