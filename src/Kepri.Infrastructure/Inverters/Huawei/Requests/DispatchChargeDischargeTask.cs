using Kepri.API.Models.Tables;
using Kepri.API.Models.Tables.PVPlant;
using Kepri.Domain.DBModels;
using Kepri.Domain.Entities;
using Kepri.Infrastructure.Inverters.GenericModels;
using Newtonsoft.Json;

namespace Kepri.Domain.Inverters.Huawei;


public class DispatchChargeDischargeTask{
    public string plantCode {get; set;}
    public string batteryDn { get; set; }
    public int dispatchPower { get; set; }
    [JsonIgnore]
    public DateTime startTime { get; set; }
    public DispatchChargeDischargeTask(PvPlant plant, HuaweiDetail details, EJobType jobType, DateTime _startTime)
    {
        plantCode = details.PlantCodes;
        batteryDn = details.BatteryDeviceNumber;
        switch(jobType){
            case EJobType.CHARGE:
                dispatchPower=(int)plant.BatteryChargeRateAc!*1000;
                break;
            case EJobType.DISCHARGE:
                dispatchPower = (int)plant.BatteryDischargeRate!*1000;
                break;
        }   
        startTime = _startTime;
    }
    public DispatchChargeDischargeTask(){
        plantCode = default!;
        batteryDn = default!;
    }
}