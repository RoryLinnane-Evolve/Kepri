using System;
using Kepri.Domain.Inverters;

namespace Kepri.Infrastructure.Inverters.GenericModels;

public class GenericChargeOrDischargeTask
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public EJobType JobType { get; set; }
    public GenericChargeOrDischargeTask(DateTime startTime, DateTime endTime, EJobType jobType)
    {
        StartTime=startTime;
        EndTime = endTime;
        JobType=jobType;
    }
}
