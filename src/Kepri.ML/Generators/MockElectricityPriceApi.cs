using Kepri.ML.RLModels;

namespace Kepri.Tests.Mocks;

public class MockElectricityPriceApi(int seed)
{
    private readonly Random _random = new(seed);
    
    public List<ElectricityRateTimeslot> GetElectricityRates1Day()
    {
        // Irish electricity providers typically have different rates for:
        // - Night rate (23:00-08:00): Cheapest
        // - Day rate (08:00-17:00 & 19:00-23:00): Medium
        // - Peak rate (17:00-19:00): Most expensive

        // Base prices in Euro cents per kWh (excluding VAT)
        // These ranges are typical for Irish variable rate plans
        decimal nightBaseRate = 15.0m + (decimal)(_random.NextDouble() * 5.0); // 15-20c/kWh
        decimal dayBaseRate = 25.0m + (decimal)(_random.NextDouble() * 8.0);   // 25-33c/kWh
        decimal peakBaseRate = 35.0m + (decimal)(_random.NextDouble() * 15.0);  // 35-50c/kWh

        // Add some daily variation (±10%)
        decimal dailyVariation = 0.9m + (decimal)(_random.NextDouble() * 0.2f);

        var rates = new List<ElectricityRateTimeslot>
        {
            // Night rate (23:00-08:00)
            new()
            {
                PricePerKwh = nightBaseRate * dailyVariation / 100m, // Convert cents to Euro
                StartTime = new TimeOnly(23, 0),
                EndTime = new TimeOnly(0, 0)
            },
            new()
            {
                PricePerKwh = nightBaseRate * dailyVariation / 100m,
                StartTime = new TimeOnly(0, 0),
                EndTime = new TimeOnly(8, 0)
            },
            // Day rate (08:00-17:00)
            new()
            {
                PricePerKwh = dayBaseRate * dailyVariation / 100m,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(17, 0)
            },
            // Peak rate (17:00-19:00)
            new()
            {
                PricePerKwh = peakBaseRate * dailyVariation / 100m,
                StartTime = new TimeOnly(17, 0),
                EndTime = new TimeOnly(19, 0)
            },
            // Day rate (19:00-23:00)
            new()
            {
                PricePerKwh = dayBaseRate * dailyVariation / 100m,
                StartTime = new TimeOnly(19, 0),
                EndTime = new TimeOnly(23, 0)
            }
        };

        return rates;
    }
}
