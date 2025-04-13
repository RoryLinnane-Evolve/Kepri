using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Kepri.Infrastructure.Solcast
{
    public class SolcastForecast
    {
        [JsonProperty("forecasts")]
        public List<Forecast> Forecasts { get; set; } = default!;
    }

    public class Forecast
    {
        [JsonProperty("pv_estimate")]
        public double PvEstimate { get; set; }

        [JsonProperty("pv_estimate10")]
        public double PvEstimate10 { get; set; }

        [JsonProperty("pv_estimate90")]
        public double PvEstimate90 { get; set; }

        [JsonProperty("period_end")]
        public DateTime PeriodEnd { get; set; }

        [JsonProperty("period")]
        public string Period { get; set; } = default!;
    }
}