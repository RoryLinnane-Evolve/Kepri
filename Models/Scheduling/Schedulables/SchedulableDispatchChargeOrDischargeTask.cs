using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KepriAPI.Models.Inverter.Requests;

namespace KepriAPI.Models.Scheduling
{
    public class SchedulableDispatchChargeOrDischargeTask
    {
        public DateTime timeOfSending { get; set; }
        public DispatchChargeDischargeTask task { get; set; }
        public SchedulableDispatchChargeOrDischargeTask(DateTime _timeOfSending, DispatchChargeDischargeTask _task)
        {
            timeOfSending = _timeOfSending;
            task = _task;
        }
    }
}