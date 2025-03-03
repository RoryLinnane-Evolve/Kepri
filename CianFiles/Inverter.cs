// // File: Inverter.cs
// // Author: Cian McNamara
// // Date: 06/09/2023

// using Newtonsoft.Json;
// using System;
// using System.Collections.Generic;
// using System.Linq;
// using System.Net;
// using System.Net.Http;
// using System.Net.Http.Headers;
// using System.Text;
// using System.Threading;
// using System.Threading.Tasks;

// namespace KepriAPI.Models {
//     class Inverter {
//         public double targetSOC;
//         private string plantCodes;
//         private int controlType;
//         private int dispatchSwitch;
//         private int powerDispatch;
//         private long requestID;
//         private string XSRFTOKEN;
//         public double currentSOC = 5;
//         public Inverter() {
//             plantCodes = "NE=35119828";
//             controlType = 1;
//             targetSOC = 100;
//             dispatchSwitch = 0;
//             powerDispatch = 5000;
//             requestID = DateTimeOffset.Now.ToUnixTimeSeconds();
//             XSRFTOKEN = GetToken().ToString();
//         }

//         public async Task ChargeBattery() {
//             ServicePointManager.ServerCertificateValidationCallback += (o, c, ch, er) => true;
//             string inverterUrl = "";
//             using (var client = new HttpClient()) {
//                 var content = new StringContent($"");

//                 client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
//                 client.DefaultRequestHeaders.Add("XSRF-TOKEN", XSRFTOKEN);
//                 client.Timeout = TimeSpan.FromSeconds(10);

//                 var response = await client.PostAsync(inverterUrl, content);
//                 var responseMessage = await response.Content.ReadAsStringAsync();

//                 Console.WriteLine(response);

//                 // if (deserializedResponseMessage.data != null) {
//                 //     Console.WriteLine(deserializedResponseMessage.message);
//                 //     Console.WriteLine($"{targetSOC}%");
//                 // } else {
//                 //     Console.WriteLine("Request failed with status code: " + deserializedResponseMessage.message);
//                 //     Console.WriteLine("Retrying...");
//                 //     Thread.Sleep(3000);
//                 //     await ChargeBattery();
//                 // }
//                 client.Dispose();
//             }
//         }
//         public async Task UpdateBatteryCurrentStateOfCharge() {
//             string batteryUrl = "";
//             var handler = new HttpClientHandler {
//                 ServerCertificateCustomValidationCallback = (request, cert, chain, errors) => {
//                     Console.WriteLine("SSL error skipped"); 
//                     return true;
//                 } 
//             };

//             using (var client = new HttpClient(handler)) {
//                 var content = new StringContent($"{{\"plantCodes\": \"{plantCodes}\"}}", Encoding.UTF8, "application/json");
//                 content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);

//                 client.Timeout = TimeSpan.FromSeconds(10);

//                 var response = await client.PostAsync(batteryUrl, content);
//                 var responseMessage = response.Content.ReadAsStringAsync();

//                 Console.WriteLine(responseMessage);

//                 // if (deserializedResponseMessage.data != null) {
//                 //     currentSOC = deserializedResponseMessage.data[0].dataItemMap.batterySOC;
//                 // } 
//                 // else {
//                 //     Console.WriteLine("Request failed with status code: " + deserializedResponseMessage.message);
//                 //     Console.WriteLine("Retrying...");
//                 //     Thread.Sleep(3000);
//                 //     await UpdateBatteryCurrentStateOfCharge();
//                 // }
//                 // throw new Exception("Battery -1");
//             }
//         }
//         public static string GetToken() {
//             using (var client = new HttpClient()) {
//                 var url = "https://eu5.fusionsolar.huawei.com/thirdData/login";
//                 var content = new StringContent($"");

//                 var response = client.PostAsync(url, content).Result;

//                 if (response.IsSuccessStatusCode) {
//                     IEnumerable<string> tokens;
//                     response.Headers.TryGetValues("xsrf-token", out tokens);
//                     string token = tokens.First();
//                     return token;
//                 } else {
//                     Console.WriteLine("Request failed with status code: " + response.StatusCode);
//                     return response.StatusCode.ToString();
//                 }
//             }
//         }
//     }
// }
