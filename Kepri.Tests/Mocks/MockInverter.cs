using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using Kepri.Domain.DBModels;
using Kepri.Infrastructure.Inverters;
using Kepri.Infrastructure.Inverters.GenericModels;
using Microsoft.IdentityModel.Tokens;

namespace Kepri.Tests.Mocks;

public class MockInverter : BaseInverter, IInverter
{
    private readonly Random _random;
    public MockInverter(int seed)
    {
        _random = new Random(seed);
        // Generates a random TimeOnly at 22:00, 22:30, 23:00, or 23:30
        int[] validHours = { 22, 23, 0 };
        int hour = validHours[_random.Next(validHours.Length)];
        int minute = _random.Next(2) * 30; // 0 or 30
        BasePlant = new PvPlant()
        {
            Name = Guid.NewGuid().ToString(),
            InverterCapacityAc = _random.NextInt64(3, 6),
            PanelsCapacityDc = _random.NextInt64(2, 10),
            BatteryChargeRateAc = _random.NextInt64(2, 3),
            BatteryChargeRateDc = _random.Next(-5, -4),
            BatteryDischargeRate = _random.Next(4, 5),
            BatteryCapacity = _random.Next(5, 15),
            NightRateStart = new TimeOnly(hour, minute),
            NightRateEnd = new TimeOnly(_random.Next(6, 9), minute)
        };
    }
    public override async Task<double> GetCurrentSoc()
    {
        return _random.NextInt64(0, (long)BasePlant.BatteryCapacity/2);
    }

    public override async Task<RealtimeDatum> GetRealTimeData()
    {
        throw new NotImplementedException();
    }

    public override async Task<double> GetTargetSOC()
    {
        double half = BasePlant.BatteryCapacity / 2;
        return half + (half * _random.NextDouble());
    }

    public override void SetNightChargeDischargeJobs()
    {
        throw new NotImplementedException();
    }
    public async Task<(IEnumerable<GenericChargeOrDischargeTask>, double, double)> GetNightlyTasks()
    {
        return await base.GetNightlyTasksNEW();
    }

    public override void SetSettings()
    {
        throw new NotImplementedException();
    }
}
