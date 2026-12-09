using System.IO;
using System.Security.Cryptography;
using System.Text;
namespace AlterEgo.App.Services;
public class SecureSettingsService {
    private readonly string _file;
    public SecureSettingsService(string? dir = null) {
        var baseDir = dir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlterEgo");
        Directory.CreateDirectory(baseDir);
        _file = Path.Combine(baseDir, "apikey.dat");
    }
    public void SaveApiKey(string key) {
        if (string.IsNullOrWhiteSpace(key)) { if (File.Exists(_file)) File.Delete(_file); return; }
        File.WriteAllBytes(_file, ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), null, DataProtectionScope.CurrentUser));
    }
    public string? LoadApiKey() {
        if (!File.Exists(_file)) return null;
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(_file), null, DataProtectionScope.CurrentUser)); }
        catch { return null; }
    }
    public bool HasApiKey() => !string.IsNullOrWhiteSpace(LoadApiKey());
}
