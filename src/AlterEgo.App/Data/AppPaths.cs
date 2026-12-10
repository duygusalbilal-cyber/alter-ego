using System.IO;
namespace AlterEgo.Data;

public static class AppPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "AlterEgo");

    public static string Database =>
        Path.Combine(Root, "alterego.db");

    public static string Images =>
        Path.Combine(Root, "Images");

    public static string Settings =>
        Path.Combine(Root, "settings.json");

    public static string Secrets =>
        Path.Combine(Root, "credentials.dat");

    public static void Initialize()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Images);
    }
}