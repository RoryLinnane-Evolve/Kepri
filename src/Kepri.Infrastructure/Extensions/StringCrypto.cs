using System;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;

namespace Kepri.Infrastructure.Extensions;

public static class StringCrypto
{
    private static byte[]? _key;
    private static byte[]? _iv;

    public static void SetEncryptionConfiguration(IConfiguration configuration)
    {
        var keyBase64 = configuration["Crypto:Key"];
        var ivBase64 = configuration["Crypto:IV"];

        if (string.IsNullOrWhiteSpace(keyBase64) || string.IsNullOrWhiteSpace(ivBase64))
            throw new Exception("Encryption key or IV not found in configuration.");

        _key = Convert.FromBase64String(keyBase64);
        _iv = Convert.FromBase64String(ivBase64);
    }

    public static string EncryptSecret(this string plainText)
    {
        EnsureKeyAndIv();

        using var aes = Aes.Create();
        aes.Key = _key!;
        aes.IV = _iv!;

        using var encryptor = aes.CreateEncryptor();
        using var ms = new MemoryStream();
        using var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write);
        using var sw = new StreamWriter(cs);

        sw.Write(plainText);
        sw.Close();

        return Convert.ToBase64String(ms.ToArray());
    }

    public static string DecryptSecret(this string cipherText)
    {
        EnsureKeyAndIv();

        var buffer = Convert.FromBase64String(cipherText);

        using var aes = Aes.Create();
        aes.Key = _key!;
        aes.IV = _iv!;

        using var decryptor = aes.CreateDecryptor();
        using var ms = new MemoryStream(buffer);
        using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
        using var sr = new StreamReader(cs);

        return sr.ReadToEnd();
    }

    private static void EnsureKeyAndIv()
    {
        if (_key == null || _iv == null)
            throw new InvalidOperationException("Encryption configuration not set. Call SetEncryptionConfiguration() at startup.");
    }
}
