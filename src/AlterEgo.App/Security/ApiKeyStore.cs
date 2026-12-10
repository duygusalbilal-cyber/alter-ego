using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using AlterEgo.Data;

namespace AlterEgo.Security;

public static class ApiKeyStore
{
    public static void Save(string key)
    {
        AppPaths.Initialize();

        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("API key required");

        byte[] raw = Encoding.UTF8.GetBytes(key.Trim());

        try
        {
            byte[] encrypted = ProtectedData.Protect(
                raw, null, DataProtectionScope.CurrentUser);

            File.WriteAllBytes(AppPaths.Secrets, encrypted);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(raw);
        }
    }

    public static string Load()
    {
        if (!File.Exists(AppPaths.Secrets))
            return "";

        byte[] raw = ProtectedData.Unprotect(
            File.ReadAllBytes(AppPaths.Secrets),
            null, DataProtectionScope.CurrentUser);

        try
        {
            return Encoding.UTF8.GetString(raw);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(raw);
        }
    }

    public static void Delete()
    {
        if (File.Exists(AppPaths.Secrets))
            File.Delete(AppPaths.Secrets);
    }
}