using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Kepri.Infrastructure.Inverters;

public class RealtimeAnalyticsV6Response
{
    public List<Datum> data { get; set; } = default!;
    public int failCode { get; set; }
    public object message { get; set; } = default!;
    public Params @params { get; set; } = default!;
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
        public string stationCode { get; set; } = default!;
        public DataItemMap dataItemMap { get; set; } = default!;
    }

    public class Params
    {
        public long currentTime { get; set; }
        public string stationCodes { get; set; } = default!;
    }
}

