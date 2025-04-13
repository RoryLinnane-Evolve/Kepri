using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Kepri.Domain.Inverters;
using Kepri.Domain.Inverters.Huawei;

namespace Kepri.API.Models.Scheduling
{
    public class SchedulableChargeOrDischargeTask
    {
        public DateTime timeOfSending { get; set; }
        public ChargeOrDischargeTask task { get; set; }
        public SchedulableChargeOrDischargeTask(DateTime _timeOfSending, ChargeOrDischargeTask _task)
        {
            timeOfSending = _timeOfSending;
            task = _task;
        }
    }
}