using System;
using Kepri.Domain.Inverters.Huawei;
using Kepri.Infrastructure.Inverters.GenericModels;
using static Kepri.Domain.Inverters.Huawei.WorkingModeRequest;

namespace Kepri.Infrastructure.Extensions;

public static class GenericModelExtensions
{
    public static List<ChargingAndDischargingTimeWindow> ToHuawei(this IEnumerable<GenericChargeOrDischargeTask> taskList){
        List<ChargingAndDischargingTimeWindow> result = new(); 
        foreach(var task in taskList){
            result.Add(
                new(
                    task.StartTime.ToString("HH:mm"), 
                    task.EndTime.ToString("HH:mm"),
                    task.JobType switch{
                        EJobType.CHARGE=>"charge", 
                        EJobType.DISCHARGE => "discharge",
                        _=>"charge"
                    },
                    [task.StartTime.DayOfWeek == 0 ? 7: (int)task.StartTime.DayOfWeek]
                )
            );
        }
        return result;
    }
}
