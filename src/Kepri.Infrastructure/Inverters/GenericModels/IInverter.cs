using System;
using Kepri.Domain.DBModels;
using Kepri.Domain.Entities;
using Kepri.Infrastructure.DB;

namespace Kepri.Infrastructure.Inverters;

public interface IInverter
{
    public PvPlant BasePlant { get; }

    /// <summary>
    /// Gets the current state of the PV system.
    /// </summary>
    /// <returns></returns>
    public Task<RealtimeDatum> GetRealTimeData();
    public void SetNightChargeDischargeJobs();
    public Task<double> GetCurrentSoc();
    public void SetSettings();
}
