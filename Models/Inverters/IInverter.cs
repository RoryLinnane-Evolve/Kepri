using KepriAPI.Models.Inverter.Requests;

namespace KepriAPI.Models.Inverters;

public interface IInverter
{
    double GetCurrentSOC();
    double GetDesiredSOC();
    double GetForecastPower();
    RealTimeData GetRealTimeData();
    void SetChargeOrDischargeTimes();
    Task SetWorkingMode(WorkingModeRequest workingMode);
}