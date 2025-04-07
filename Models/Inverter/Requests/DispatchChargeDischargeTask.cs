using KepriAPI.Models.Tables;
using KepriAPI.Models.Tables.PVPlant;

namespace KepriAPI.Models.Inverter.Requests;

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
                dispatchPower=(int)plant.BatteryChargeRate*1000;
                break;
            case JobType.DISCHARGE:
                dispatchPower = (int)plant.BatteryDischargeRate*1000;
                break;
        }

    }
    public DispatchChargeDischargeTask(){
        
    }
}