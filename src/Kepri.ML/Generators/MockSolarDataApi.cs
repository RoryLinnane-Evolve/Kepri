using Kepri.ML.RLModels;

namespace Kepri.Tests.Mocks;

public class MockSolarDataApi(int seed)
{
    private readonly Random _random = new Random(seed);
    public List<SolarForecastTimeslot> GetForecast1Day(DateTime startDate, DateTime endDate)
    {
        return new List<SolarForecastTimeslot>();
    }
}