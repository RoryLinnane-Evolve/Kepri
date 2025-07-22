using Kepri.Domain.DBModels;

namespace Kepri.Infrastructure.Inverters.GenericModels;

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
