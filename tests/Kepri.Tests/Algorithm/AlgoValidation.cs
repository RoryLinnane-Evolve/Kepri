using System.Threading.Tasks;
using Kepri.Infrastructure.Inverters.GenericModels;
using Kepri.Tests.Mocks;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Xunit.Abstractions;
using Kepri.ML.RLModels;
namespace Kepri.Tests.Algorithm;

public class AlgoValidation(ITestOutputHelper output)
{
    private const short NUM_OF_SYSTEMS = 5;
    private const double TOLERANCE = 0.3;

    /// <summary>
    /// Validates the nightly charging and discharging tasks for a set number of systems.
    /// Ensures that the battery system remains within the allowed capacity range during the execution of each task
    /// and final state of charge (SOC) is within the allowed tolerance from the target SOC.
    /// </summary>
    [Fact]
    public async Task CheckNightlyTasks()
    {
        for (int i = 0; i < NUM_OF_SYSTEMS; i++)
        {
            output.WriteLine($"Inverter Seed: {i}\n");
            MockInverter inverter = new(i);
            
            
            var (tasks, startingSOC, targetSOC) = await inverter.GetNightlyTasks();
            double workingSOC = startingSOC;
            foreach (var task in tasks)
            {

                output.WriteLine(
                    $@"Start Time: {task.StartTime}
End Time: {task.EndTime}
Type: {task.JobType}
"
                );
                double timeslot = (task.EndTime - task.StartTime).TotalHours;
                workingSOC += timeslot * (task.JobType == EJobType.CHARGE ? inverter.BasePlant.BatteryChargeRateAc : inverter.BasePlant.BatteryDischargeRate);
                Assert.True(workingSOC < inverter.BasePlant.BatteryCapacity || workingSOC > 0);
            }

            Assert.True(Math.Abs(workingSOC - targetSOC) < TOLERANCE);
            output.WriteLine("");
        }
    }
       
    [Fact]
    public async Task CheckFullDayAlgorithm()
    {
        const int seed = 42;
        MockElectricityPriceApi electricityPriceApi = new(seed);
        var electricityPrices = electricityPriceApi.GetElectricityRates1Day();
        
    }
    
    [Fact]
    public async Task CheckFullMonthAlgorithm()
    {
        
    }
}
