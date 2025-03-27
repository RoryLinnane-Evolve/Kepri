using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KepriAPI.Models.Inverter.Responses
{
    public class RealtimeAnalyticsV6Response
    {
        public List<Datum> data { get; set; }
        public int failCode { get; set; }
        public object message { get; set; }
        public Params @params { get; set; }
        public bool success { get; set; }
        public class DataItemMap
        {
            public double total_income { get; set; }
            public double total_power { get; set; }
            public double day_on_grid_energy { get; set; }
            public double day_power { get; set; }
            public double day_use_energy { get; set; }
            public double day_income { get; set; }
            public int real_health_state { get; set; }
            public double month_power { get; set; }
        }

        public class Datum
        {
            public string stationCode { get; set; }
            public DataItemMap dataItemMap { get; set; }
        }

        public class Params
        {
            public long currentTime { get; set; }
            public string stationCodes { get; set; }
        }
    }

}