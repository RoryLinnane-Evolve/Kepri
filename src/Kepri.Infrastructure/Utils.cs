using System;
using System.Security.Cryptography;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Data;
using Dapper;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Kepri.Infrastructure.GeoApify;

namespace Kepri.Infrastructure;

public static class Utils
{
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

    

    /// <summary>
    /// Converts a time to a cron expression.
    /// </summary>
    /// <param name="time"></param>
    /// <param name="includeSeconds"></param>
    /// <returns></returns>
    public static string ToCronExpression(TimeOnly time, bool includeSeconds = false)
    {
        if (includeSeconds)
            return $"0 {time.Minute} {time.Hour} * * ?";
        else
            return $"{time.Minute} {time.Hour} * * *";
    }
}
