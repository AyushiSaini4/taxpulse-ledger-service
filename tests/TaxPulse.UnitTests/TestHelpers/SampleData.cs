using TaxPulse.Domain.Entities;
using TaxPulse.Domain.Enums;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.UnitTests.TestHelpers;

/// <summary>Shared fixtures for jurisdiction/rule scenarios exercised across tax-calculation tests.</summary>
public static class SampleData
{
    public static readonly DateTimeOffset EffectiveFrom = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>India-style intra-state supply: split 9% CGST + 9% SGST = 18% total.</summary>
    public static Jurisdiction IndiaRajasthanCgstSgst()
    {
        var code = JurisdictionCode.Create("IN-RJ").Value;
        var jurisdiction = Jurisdiction.Create(code, "India - Rajasthan (CGST/SGST)", RoundingMode.RoundPerComponent).Value;

        var cgst = TaxRule.Create(jurisdiction.Id, TaxComponentType.Cgst, 9.00m, EffectiveFrom).Value;
        var sgst = TaxRule.Create(jurisdiction.Id, TaxComponentType.Sgst, 9.00m, EffectiveFrom).Value;

        jurisdiction.AddRule(cgst);
        jurisdiction.AddRule(sgst);

        return jurisdiction;
    }

    /// <summary>India-style inter-state supply: single 18% IGST component.</summary>
    public static Jurisdiction IndiaInterStateIgst()
    {
        var code = JurisdictionCode.Create("IN-INTERSTATE").Value;
        var jurisdiction = Jurisdiction.Create(code, "India - Inter-state (IGST)", RoundingMode.RoundPerComponent).Value;

        var igst = TaxRule.Create(jurisdiction.Id, TaxComponentType.Igst, 18.00m, EffectiveFrom).Value;
        jurisdiction.AddRule(igst);

        return jurisdiction;
    }

    /// <summary>US use-tax style: State + County + City + Special district, summed with RoundOnTotal.</summary>
    public static Jurisdiction UsCaliforniaLosAngeles()
    {
        var code = JurisdictionCode.Create("US-CA-LOSANGELES").Value;
        var jurisdiction = Jurisdiction.Create(code, "USA - California - Los Angeles", RoundingMode.RoundOnTotal).Value;

        jurisdiction.AddRule(TaxRule.Create(jurisdiction.Id, TaxComponentType.State, 6.00m, EffectiveFrom).Value);
        jurisdiction.AddRule(TaxRule.Create(jurisdiction.Id, TaxComponentType.County, 0.25m, EffectiveFrom).Value);
        jurisdiction.AddRule(TaxRule.Create(jurisdiction.Id, TaxComponentType.City, 1.00m, EffectiveFrom).Value);
        jurisdiction.AddRule(TaxRule.Create(jurisdiction.Id, TaxComponentType.Special, 2.25m, EffectiveFrom).Value);

        return jurisdiction;
    }

    /// <summary>Zero-rated/out-of-scope jurisdiction: no effective rules at all.</summary>
    public static Jurisdiction ZeroRated()
    {
        var code = JurisdictionCode.Create("ZZ-ZERORATED").Value;
        return Jurisdiction.Create(code, "Zero-rated test jurisdiction", RoundingMode.RoundPerComponent).Value;
    }
}
