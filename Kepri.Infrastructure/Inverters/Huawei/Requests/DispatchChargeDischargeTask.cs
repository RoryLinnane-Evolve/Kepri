using Kepri.API.Models.Tables;
using Kepri.API.Models.Tables.PVPlant;
using Kepri.Domain.Entities;

namespace Kepri.Domain.Inverters.Huawei;


public class DispatchChargeDischargeTask{
    public string plantCode {get; set;}
    public string batteryDn { get; set; }
    public int dispatchPower { get; set; }
    public DispatchChargeDischargeTask(PVPlant plant, JobType jobType)
    {
        plantCode = plant.PlantCodes;
        //FIX THIS ********************************
        batteryDn = "NE=147355273";
        switch(jobType){
            case JobType.STOP:
                dispatchPower = 0;
            break; 
            case JobType.CHARGE:
                dispatchPower=(int)plant.BatteryChargeRate!*1000;
                break;
            case JobType.DISCHARGE:
                dispatchPower = (int)plant.BatteryDischargeRate!*1000;
                break;
        }

    }
    public DispatchChargeDischargeTask(){
        plantCode = default!;
        batteryDn = default!;
    }
}