using System;
using Kepri.Domain.DBModels;
using Kepri.Infrastructure.Inverters.GenericModels;
using Kepri.Infrastructure.Inverters.Huawei.Requests;
using Kepri.Infrastructure.Inverters.Solis.Requests;
using static Kepri.Infrastructure.Inverters.Huawei.Requests.WorkingModeRequest;

namespace Kepri.Infrastructure.Extensions;

public static class GenericModelExtensions
{

    /// <summary>
    /// Converts the list of generic tasks to huawei specific tasks for huawei Time of use mode
    /// </summary>
    /// <param name="taskList">this</param>
    /// <returns></returns>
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

    /// <summary>
    /// Converts the list of generic tasks to huawei specific tasks for huawei third party dispatch mode
    /// </summary>
    /// <param name="taskList">this</param>
    /// <returns></returns>
    public static List<DispatchChargeDischargeTask> ToHuaweiDispatch(this IEnumerable<GenericChargeOrDischargeTask> taskList, PvPlant plant, HuaweiDetail details){
        List<DispatchChargeDischargeTask> result = []; 
        foreach(var task in taskList){
            result.Add(
                new(plant, details, task.JobType, task.StartTime)
            );
        }
        return result;
    }


    public static List<SolisChargeOrDischargeRequest> ToSolis(this IEnumerable<GenericChargeOrDischargeTask> taskList){
        List<SolisChargeOrDischargeRequest> result = new(); 
        foreach(var task in taskList){
            // result.Add()
        }
        return result;
    }

}