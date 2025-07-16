using System.Data;
using System.Data.Common;
using Dapper;
using Kepri.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Supabase;
using Kepri.API.Models.Tables;
using NuGet.Protocol;

namespace Kepri.API.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    public class TimeSeriesController : ControllerBase
    {
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<TimeSeriesController> _logger;
        private readonly Client _supabase;
        private readonly string[] validGranularities = { "minute","15min", "hour", "day", "week", "month", "year" };
        public TimeSeriesController(IDbConnection dbConnection, ILogger<TimeSeriesController> logger, Client supabase)
        {
            _dbConnection = dbConnection;
            _logger = logger;
            _supabase = supabase;
        }

        [HttpPost]
        [Authorize]
        public async Task<IResult> Post([FromBody] TimeSeriesOptions options)
        {
            try
            {
                // Validate granularity
                
                if (string.IsNullOrEmpty(options.Granularity) || !validGranularities.Contains(options.Granularity.ToLower()))
                {
                    return Results.BadRequest("Invalid granularity. Valid options are: 15min, minute, hour, day, week, month, year.");
                }

                // Build the dynamic SELECT clause
                string selectedFields = "";
                if (options.BatterySOC) selectedFields += "AVG(realtime_data.battery_dod) as battery_dod,";
                if (options.BatterySOC) selectedFields += "AVG(realtime_data.battery_soc) as battery_soc,";
                if (options.LoadPower) selectedFields += "AVG(realtime_data.load_power) as load_power,";
                if (options.MeterPower) selectedFields += "AVG(realtime_data.meter_power) as meter_power,";
                if (options.BatteryPower) selectedFields += "AVG(realtime_data.battery_power) as battery_power,";
                if (options.PVPower) selectedFields += "AVG(realtime_data.pv_power) as pv_power,";
                if (options.DayIncome) selectedFields += "AVG(realtime_data.day_income) as day_income,";

                // Remove trailing comma
                if (selectedFields.EndsWith(","))
                {
                    selectedFields = selectedFields.Substring(0, selectedFields.Length - 1);
                }

                // If no fields are selected, return a bad request
                if (string.IsNullOrEmpty(selectedFields))
                {
                    return Results.BadRequest("No fields selected for the query.");
                }

                string timeSeriesExpression;
                string granularityParam = options.Granularity.ToLower();
                
                // Special handling for 15-minute intervals
                if (granularityParam == "15min")
                {
                    // Round to nearest 15-minute interval
                    timeSeriesExpression = "DATE_TRUNC('hour', timestamp) + INTERVAL '15 min' * ROUND(EXTRACT(MINUTE FROM timestamp) / 15.0)";
                }
                else
                {
                    // Use standard DATE_TRUNC for other granularities
                    timeSeriesExpression = "DATE_TRUNC(@Granularity, timestamp)";
                }

                // Build the SQL query with dynamic time bucketing
                string sql = $@"
                SELECT 
                    {timeSeriesExpression} as timestamp,
                    {selectedFields}
                FROM 
                    realtime_data
                WHERE 
                    timestamp >= @From AND timestamp <= @To AND plant_id = @PlantId
                GROUP BY 
                    {timeSeriesExpression}
                ORDER BY 
                    timestamp ASC;";

                // Execute the query using Dapper
                var parameters = new
                {
                    Granularity = granularityParam == "15min" ? "hour" : granularityParam, // Only used if not 15min
                    From = options.From,
                    To = options.To,
                    PlantId = new Guid(options.PlantId)
                };

                var result = await _dbConnection.QueryAsync(sql, parameters);

                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching time series data.");
                return Results.Problem("An error occurred while processing your request.");
            }
            finally
            {
                if (_dbConnection.State == ConnectionState.Open)
                {
                    _dbConnection.Close();
                }
            }
        }

        public class TimeSeriesOptions
        {
            public DateTime From { get; set; }
            public DateTime To { get; set; }
            public string PlantId { get; set; } = default!;
            public string? Granularity { get; set; }
            public bool BatteryDOD { get; set; }
            public bool BatterySOC { get; set; }
            public bool LoadPower { get; set; }
            public bool MeterPower { get; set; }
            public bool BatteryPower { get; set; }
            public bool PVPower { get; set; }
            public bool DayIncome { get; set; }
        }

    }
}