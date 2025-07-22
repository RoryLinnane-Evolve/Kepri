using Kepri.Domain.DBModels;

namespace Kepri.Infrastructure.Inverters.Huawei.Requests;

public class ChargeOrDischargeTask
{
    public List<ChargeOrDischargeTaskItem> tasks {get; private set; }

    /// <summary>
    /// Initiates a charge or discharge message to be sent to the inverter
    /// </summary>
    /// <param name="plant">the pv plant you would like to send the job to</param>
    /// <param name="details">The huawei specific plant details of the plant</param>
    /// <param name="jobType">The type of the job (CHARGE, DISCHARGE, STOP)</param>
    /// <param name="minutes">The total number of minutes you would like the job to run for</param>
    public ChargeOrDischargeTask(PvPlant plant, HuaweiDetail details, JobType jobType, int minutes)
    {
        tasks =
        [
            new ChargeOrDischargeTaskItem(plant, details, jobType, minutes),
        ];
    }
    public ChargeOrDischargeTask(){
        tasks=new();
    }

    public class ChargeOrDischargeTaskItem
    {
        public string plantCode { get; set; }
        public int dispatchSwitch { get; set; }
        public int controlType { get; set; }
        public int dispatchTime { get; set; }
        public int powerDispatch { get; set; }

        public ChargeOrDischargeTaskItem(PvPlant plant, HuaweiDetail details, JobType jobType, int minutes)
        {
            powerDispatch = jobType switch
            {
                JobType.STOP => 0,
                JobType.CHARGE => (int)(plant.BatteryChargeRateAc * 1000),
                JobType.DISCHARGE => (int)(plant.BatteryDischargeRate * 1000),
                _ => powerDispatch
            };

            plantCode = details.PlantCodes;
            dispatchTime = minutes;
            controlType = 2;
            dispatchSwitch = (int)jobType;
        }
    }
}

public enum JobType
{
    STOP = 0,
    CHARGE = 1,
    DISCHARGE = 2
}
