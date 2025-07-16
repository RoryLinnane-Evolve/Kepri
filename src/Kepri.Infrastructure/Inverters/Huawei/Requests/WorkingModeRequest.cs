using Kepri.API.Models.Tables;
using Kepri.API.Models.Tables.PVPlant;
using Kepri.Domain.DBModels;
using Kepri.Domain.Entities;
using Kepri.Infrastructure.DB;
using Newtonsoft.Json;

namespace Kepri.Domain.Inverters.Huawei;

public class WorkingModeRequest
{
    
    public List<WorkingMode>? tasks { get; set; }

    public WorkingModeRequest(PvPlant plant, 
    HuaweiDetail details,
    InverterOperationMode inverterMode,
    RedundantPVEPriority redundantPVEPriority, 
    List<ChargingAndDischargingTimeWindow> times){
        tasks = [
            new(
                details.PlantCodes!,
                inverterMode switch{
                    InverterOperationMode.TOU=>"TOU",
                    InverterOperationMode.MAXSELFCONSUMPTION=>"maximumSelfConsumption",
                    InverterOperationMode.THIRDPARTYDISPATCH=>"thirdPartyDispatch",
                    _=>"TOU"
                },
                redundantPVEPriority switch{
                    RedundantPVEPriority.FEEDTOGRID => "fedToGridPreference",
                    RedundantPVEPriority.CHARGEPREFERENCE => "chargePreference",
                    _ => "chargePreference"
                },
                Convert.ToInt32(plant.BatteryChargeRateAc),
                times                
            )
        ];
    }

    public WorkingModeRequest(PvPlant plant, 
    HuaweiDetail details,
    InverterOperationMode inverterMode){
        tasks = [
            new(
                details.PlantCodes!,
                inverterMode switch{
                    InverterOperationMode.TOU=>"TOU",
                    InverterOperationMode.MAXSELFCONSUMPTION=>"maximumSelfConsumption",
                    InverterOperationMode.THIRDPARTYDISPATCH=>"thirdPartyDispatch",
                    _=>"TOU"
                }
            )
        ];
    }

    public class ChargingAndDischargingTimeWindow
    {
        public string startTime { get; set; }
        public string endTime { get; set; }
        public string chargeOrDischarge { get; set; }
        public List<int> repeat { get; set; }

        public ChargingAndDischargingTimeWindow(string _startTime, string _endTime, string _chargeOrDischarge,List<int> _repeat){
            startTime = _startTime;
            endTime=_endTime;
            chargeOrDischarge=_chargeOrDischarge;
            repeat = _repeat;
        }
    }

    public class WorkingMode
    {
        public string plantCode { get; set; }
        public string operationMode { get; set; }
        public string? redundantPVEnergyPriority { get; set; }
        public int? allowedAcChargePower { get; set; }
        public List<ChargingAndDischargingTimeWindow>? chargingAndDischargingTimeWindow { get; set; }
        public WorkingMode(string _plantCode, string _operationMode, string _redundantPVEnergyPriority, int? _allowedAcChargePower, List<ChargingAndDischargingTimeWindow> times)
        {
            plantCode = _plantCode;
            operationMode = _operationMode;
            redundantPVEnergyPriority = _redundantPVEnergyPriority;
            allowedAcChargePower = _allowedAcChargePower;
            chargingAndDischargingTimeWindow = times;
        }

        public WorkingMode(string _plantCode, string _operationMode)
        {
            plantCode=_plantCode;
            operationMode=_operationMode;
        }
    }

    
}
public enum ChargeSetting{
        CHARGE,
        DISCHARGE,
        CHARGEORDISCHARGE
    }

    public enum InverterOperationMode{
        /// <summary>
        /// you can manually set the charge and discharge time segments. 
        /// This mode applies to the PV+ESS system and ESS-only system where electricity prices at peak and off-peak hours are different and power meters are available.
        /// </summary>
        TOU,
        /// <summary>
        /// PV power is preferentially supplied to loads and the surplus power is used to charge batteries. 
        /// If the ESS is fully charged or is being charged at full power, the surplus PV energy is fed to the power grid. 
        /// When PV power is insufficient or no PV power can be generated at night, the ESS discharges power to loads. 
        /// This improves the self-consumption rate and energy self-sufficiency rate, and reduces electricity costs. 
        /// The grid cannot charge the ESS but can supply power to loads.
        /// This mode applies to areas where the electricity price is high, or areas where the FIT subsidy is low or unavailable. 
        /// The PV+ESS system generates sufficient PV power for loads and uses the surplus
        /// PV power to charge the ESS (if the PV power is insufficient for loads, the TOU mode is recommended).
        /// </summary>
        MAXSELFCONSUMPTION,
        /// <summary>
        /// the battery enters the standby state and waits for the charge and discharge commands from the customer. 
        /// For details, see https://support.huawei.com/enterprise/en/doc/EDOC1100427895/e7a85f85/scenario-based-practices-of-battery-scheduling#EN-US_TOPIC_0000001861675944
        /// </summary>
        THIRDPARTYDISPATCH
    }

    public enum RedundantPVEPriority{
        /// <summary>
        /// When the PV power is greater than the load power, the surplus PV energy is preferentially fed to the grid. 
        /// When the maximum output power of the device is reached, the surplus energy is used to charge the batteries. 
        /// This setting is applicable to the scenario where the FIT is higher than the electricity price and the grid cannot charge the ESS.
        /// </summary>
        FEEDTOGRID,
        /// <summary>
        /// When the PV power is greater than the load power, the surplus PV energy is used to charge the batteries. 
        /// After the maximum charge power is reached or the batteries are fully charged, the surplus PV energy is fed to the grid.
        /// </summary>
        CHARGEPREFERENCE
    }