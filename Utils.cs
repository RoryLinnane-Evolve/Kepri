using System;
using System.Text;

namespace KepriAPI;

public static class Utils
{

    /// <summary>
    /// This method gets the xsrf token from the huawei fusion solar api needed to communicate with the huawei inverter
    /// </summary>
    /// <param name="userName">The username of the user, for the fusion solar platform</param>
    /// <param name="systemCode">the systemCode or passord of the user for the fusion solar platform</param>
    /// <returns></returns>
    public static string GetInverterToken(string userName, string systemCode, HttpClient _httpClient)
    {

        var url = "https://eu5.fusionsolar.huawei.com/thirdData/login";
        var content = new StringContent($"{{\"userName\":\"{userName}\",\"systemCode\":\"{systemCode}\"}}", Encoding.UTF8, "application/json");

        var response = _httpClient.PostAsync(url, content).Result;

        if (response.IsSuccessStatusCode)
        {
            IEnumerable<string> tokens;
            response.Headers.TryGetValues("xsrf-token", out tokens);
            string token = tokens.First();
            return token;
        }
        else
        {
            Console.WriteLine("Request failed with status code: " + response.StatusCode);
            return response.StatusCode.ToString();
        }
    }
}