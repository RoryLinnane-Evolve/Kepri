using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using KepriAPI.Models.Tables;
using KepriAPI.Models.Tables.PVPlant;

namespace KepriAPI.Models.Inverter.Requests
{
    public class ChargeOrDischargeTask
    {
        public List<ChargeOrDischargeTaskItem> tasks {get; private set; }
        /// <summary>
        /// Initiates a charge or discharge message to be sent to the inverter
        /// </summary>
        /// <param name="plant">the pv plant you would like to send the job to</param>
        /// <param name="jobType">The type of the job (CHARGE, DISCHARGE, STOP)</param>
        /// <param name="minutes">The total number of minutes you would like the job to run for</param>
        public ChargeOrDischargeTask(PVPlant plant, JobType jobType, int minutes)
        {
            tasks =
            [
                new ChargeOrDischargeTaskItem(plant, jobType, minutes),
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
            public ChargeOrDischargeTaskItem(PVPlant plant, JobType jobType, int minutes)
            {
                switch (jobType)
                {
                    case JobType.STOP:
                        this.powerDispatch = 0;
                        break;
                    case JobType.CHARGE:
                        this.powerDispatch = (int)(plant.BatteryChargeRate! * 1000);
                        break;
                    case JobType.DISCHARGE:
                        this.powerDispatch = (int)(plant.BatteryDischargeRate! * 1000);
                        break;
                }
                this.plantCode = plant.PlantCodes;
                this.dispatchTime = minutes;
                this.controlType = 2;
                this.dispatchSwitch = (int)jobType;
            }

            
        }
        
    }

    public enum JobType
    {
        STOP = 0,
        CHARGE = 1,
        DISCHARGE = 2
    }
}