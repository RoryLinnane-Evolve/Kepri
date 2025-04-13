using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Kepri.Domain.Inverters;
using Kepri.Domain.Inverters.Huawei;

namespace Kepri.API.Models.Scheduling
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