using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Kepri.Infrastructure.Inverters;
public class RealtimeAnalyticsV7Response
{
    public List<Datum> data { get; set; } = default!;
    public int failCode { get; set; }
    public string message { get; set; }= default!;
    public bool success { get; set; }
    public class DataItemMap
    {
        public double batteryDOD { get; set; }
        public double loadPower { get; set; }
        public double batterySOC { get; set; }
        public int healthState { get; set; }
        public double monthEnergy { get; set; }
        public double totalEnergy { get; set; }
        public double meterPower { get; set; }
        public double batteryPower { get; set; }
        public double pvPower { get; set; }
        public double dayEnergy { get; set; }
    }

    public class Datum
    {
        public DataItemMap dataItemMap { get; set; }= default!;
        public string plantCode { get; set; }= default!;
    }
}