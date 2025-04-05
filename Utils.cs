using System;
using System.Security.Cryptography;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Data;
using Dapper;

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


    public static int? GetRoleFromUserId(IDbConnection dbConnection, string Id)
    {
        var result = dbConnection.Query("SELECT role_id FROM user_roles WHERE user_id = @id", new { id = new Guid(Id)});
        return Convert.ToInt32(result.FirstOrDefault().role_id);
    }

    public static (string ciphertext, string iv) Encrypt(string plainText, string key)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = DeriveKey(key, 32);
            aes.GenerateIV();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using (MemoryStream ms = new MemoryStream())
            {
                using (ICryptoTransform encryptor = aes.CreateEncryptor())
                using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                using (StreamWriter sw = new StreamWriter(cs))
                {
                    sw.Write(plainText);
                }

                return (Convert.ToBase64String(ms.ToArray()), Convert.ToBase64String(aes.IV));
            }
        }
    }

    public static string Decrypt(string cipherText, string iv, string key)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = DeriveKey(key, 32);
            aes.IV = Convert.FromBase64String(iv);
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using (MemoryStream ms = new MemoryStream(Convert.FromBase64String(cipherText)))
            using (ICryptoTransform decryptor = aes.CreateDecryptor())
            using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
            using (StreamReader sr = new StreamReader(cs))
            {
                return sr.ReadToEnd();
            }
        }
    }

    private static byte[] DeriveKey(string password, int keySize)
    {
        using (var deriveBytes = new Rfc2898DeriveBytes(password, 16, 10000, HashAlgorithmName.SHA256))
        {
            return deriveBytes.GetBytes(keySize);
        }
    }
}
