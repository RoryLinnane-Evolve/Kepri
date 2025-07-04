using System.Threading.Tasks;
using Kepri.Domain.Inverters.Huawei;
using Kepri.Infrastructure.Inverters.GenericModels;
using Kepri.Tests.Mocks;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Xunit.Abstractions;

namespace Kepri.Tests;

public class AlgoValidation
{
    public const short NUM_OF_SYSTEMS = 5;

    private readonly ITestOutputHelper _output;

    public AlgoValidation(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task CheckNightlyTasks()
    {
        for (int i = 0; i < NUM_OF_SYSTEMS; i++)
        {
            _output.WriteLine($"Inverter Seed: {i}\n");
            MockInverter inverter = new(i);
            
            
            var (tasks, startingSOC, targetSOC) = await inverter.GetNightlyTasks();
            double workingSOC = startingSOC;
            foreach (var task in tasks)
            {

                _output.WriteLine(
                    $@"Start Time: {task.StartTime}
End Time: {task.EndTime}
Type: {task.JobType}
"
                );
                double timeslot = (task.EndTime - task.StartTime).TotalHours;
                workingSOC += timeslot * (task.JobType == EJobType.CHARGE ? inverter.BasePlant.BatteryChargeRateAc : inverter.BasePlant.BatteryDischargeRate);
                Assert.True(workingSOC < inverter.BasePlant.BatteryCapacity || workingSOC > 0);
            }
            Assert.True(workingSOC == targetSOC);
            _output.WriteLine("");
        }
    }
}
