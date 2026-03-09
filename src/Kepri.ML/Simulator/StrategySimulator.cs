using Kepri.ML.RLModels;

namespace Kepri.ML.Simulator;

/// <summary>
/// This is a simple simulator that simulates the behavior of a single inverter.
/// </summary>
public class StrategySimulator {
    /// <summary>
    /// Sick ahh simulation
    /// </summary>
    /// <param name="actions">The list of actions with each item in the list representing 1 minute</param>
    /// <param name="electricityPrices">The array of electricity prices over the time period of the simulation</param>
    /// <param name="houseUsage">The amount of energy the house uses per minute of the simulation</param>
    /// <param name="solarForecast">The amount of generation the house is creating per min given number of minutes in the SolarForecastTimeslot class</param>
    /// <param name="inverterProperties">The given properties of the inverter/system we are simulating for</param>
    /// <returns></returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public dynamic Run(
        List<InverterState> actions, 
        List<double> electricityPrices, 
        List<double> houseUsage,
        List<SolarForecastTimeslot> solarForecast,
        InverterProperties inverterProperties
    ) {
        // start SOC at 50%
        double soc = inverterProperties.BatteryCapacity / 2.0;

        double revenue = 0;
        double cost = 0;
        double gridImport = 0;
        double gridExport = 0;

        double timestepHours = 1.0 / 60.0; // minute resolution

        for (int minute = 0; minute < actions.Count; minute++) {
            var state = actions[minute];
            double price = electricityPrices[minute];
            double load = houseUsage[minute];         // kW
            double solar = solarForecast[minute].Generation; // kW

            double loadRemaining = load;
            double solarRemaining = solar;

            switch (state) {
                case InverterState.MAX_SELF_CONSUMPTION:
                    {
                        // 1. Solar → Load
                        double solarToLoad = Math.Min(loadRemaining, solarRemaining);
                        loadRemaining -= solarToLoad;
                        solarRemaining -= solarToLoad;

                        // 2. Solar → Battery
                        double room = inverterProperties.BatteryCapacity - soc;
                        double maxCharge = inverterProperties.BatteryChargeRateDc * timestepHours;
                        double chargeFromSolar = Math.Min(Math.Min(room, maxCharge), solarRemaining * timestepHours);
                        soc += chargeFromSolar;
                        solarRemaining -= chargeFromSolar / timestepHours;

                        // 3. Battery → Load
                        if (loadRemaining > 0) {
                            double maxDischarge = inverterProperties.BatteryDischargeRate * timestepHours;
                            double discharge = Math.Min(Math.Min(soc, maxDischarge), loadRemaining * timestepHours);
                            soc -= discharge;
                            loadRemaining -= discharge / timestepHours;
                        }

                        // 4. Solar → Grid
                        if (solarRemaining > 0) {
                            gridExport += solarRemaining * timestepHours;
                        }

                        // 5. Grid → Load
                        if (loadRemaining > 0) {
                            gridImport += loadRemaining * timestepHours;
                            cost += loadRemaining * timestepHours * price;
                        }
                        break;
                    }

                case InverterState.DISPATCH_CHARGE:
                    {
                        double maxCharge = inverterProperties.BatteryChargeRateAc * timestepHours;
                        double room = inverterProperties.BatteryCapacity - soc;
                        double actualCharge = Math.Min(maxCharge, room);
                        soc += actualCharge;

                        // Charge + cover load from grid
                        gridImport += actualCharge;
                        gridImport += load * timestepHours;
                        cost += (actualCharge + load * timestepHours) * price;
                        break;
                    }

                case InverterState.DISPATCH_DISCHARGE:
                    {
                        double maxDischarge = inverterProperties.BatteryDischargeRate * timestepHours;
                        double discharge = Math.Min(maxDischarge, soc);
                        soc -= discharge;

                        // Sell to grid
                        gridExport += discharge;
                        revenue += discharge * price;

                        // Grid covers load
                        gridImport += load * timestepHours;
                        cost += load * timestepHours * price;
                        break;
                    }

                case InverterState.IDLE:
                    {
                        // No battery action, just cover load from grid
                        gridImport += load * timestepHours;
                        cost += load * timestepHours * price;
                        break;
                    }

                case InverterState.TOU_FED_TO_GRID_PREFERENCE:
                    {
                        // Use solar + battery for export, grid covers load
                        gridExport += solarRemaining * timestepHours;
                        double maxDischarge = inverterProperties.BatteryDischargeRate * timestepHours;
                        double discharge = Math.Min(maxDischarge, soc);
                        soc -= discharge;
                        gridExport += discharge;
                        revenue += (solarRemaining * timestepHours + discharge) * price;

                        gridImport += load * timestepHours;
                        cost += load * timestepHours * price;
                        break;
                    }

                case InverterState.TOU_CHARGE_PREFERENCE:
                    {
                        // Force charging (from grid), plus cover load
                        double maxCharge = inverterProperties.BatteryChargeRateAc * timestepHours;
                        double room = inverterProperties.BatteryCapacity - soc;
                        double actualCharge = Math.Min(maxCharge, room);
                        soc += actualCharge;

                        gridImport += actualCharge;
                        gridImport += load * timestepHours;
                        cost += (actualCharge + load * timestepHours) * price;
                        break;
                    }

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        return new {
            FinalSOC = soc,
            Revenue = revenue,
            Cost = cost,
            NetProfit = revenue - cost,
            GridImport = gridImport,
            GridExport = gridExport
        };
    }
}
