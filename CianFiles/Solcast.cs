// using HomeSolarV2.Classes.Schemas;
// using Newtonsoft.Json;
// using System;
// using System.Net;

// namespace HomeSolarV2.Classes {
//     internal class Solcast {
//         private Schemas.SolcastConfigSchema config { get; set; }
//         public double pv_estimate { get; set; }
//         public double charge_percentage { get; set; }

//         public Solcast() {
//             config = new SolcastConfigSchema();
//             config.solcast_link = "";
//             config.solcast_key = "";
//             config.huawei_key = "0";
//             pv_estimate = GetPVEstimate();
//             SetChargePercentage(pv_estimate);
//         }

//         private SolcastRoot GetSolarData() {
//             string solarApi = config.solcast_link;
//             using (var client = new WebClient()) {
//                 client.Headers.Add("Accept", "application/json");
//                 client.Headers.Add("Authorization", $"Bearer {config.solcast_key}");

//                 var response = client.DownloadString(solarApi);
//                 var data = JsonConvert.DeserializeObject<Schemas.SolcastRoot>(response);

//                 client.Dispose();

//                 return data;
//             }
//         }
//         private void SetChargePercentage(double pv_estimate) {
//             if (pv_estimate > 40) {
//                 charge_percentage = 0;
//             }
//             else if (pv_estimate < 40 & pv_estimate > 35) {
//                 charge_percentage = 20;
//             }
//             else if (pv_estimate < 35 & pv_estimate > 30) {
//                 charge_percentage = 40;
//             }
//             else if (pv_estimate < 30 & pv_estimate > 25) {
//                 charge_percentage = 60;
//             }
//             else if (pv_estimate < 25 & pv_estimate > 20) {
//                 charge_percentage = 80;
//             }
//             else {
//                 charge_percentage = 100;
//             }
//         }

//         private double GetPVEstimate() {
//             var SolarData = GetSolarData();
//             double pv_count = 0;

//             for (int i = 0; i < 48; i++) {
//                 pv_count = pv_count + SolarData.forecasts[i].pv_estimate;
//             }
//             pv_count = pv_count / 2;
//             return Math.Round(pv_count, 2);
//         }
//     }
// }
