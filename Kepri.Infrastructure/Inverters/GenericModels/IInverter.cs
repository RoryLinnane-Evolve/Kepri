using System;
using Kepri.Domain.Entities;

namespace Kepri.Infrastructure.Inverters;

public interface IInverter
{
    public PVPlant BasePlant { get; }
    public Task<RealTimeData> GetRealTimeData();
    public void SetNightChargeDischargeJobs();
    public void SetSettings();
    public string GetInverterToken();
}
