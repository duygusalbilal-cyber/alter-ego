using System;
using System.IO;
using System.Windows.Media.Imaging;
using AlterEgo.Data;

namespace AlterEgo.Services;

public static class CharacterImageService
{
    public static string GetPath(string id, string kind)
    {
        if (kind != "avatar" && kind != "cover")
            throw new ArgumentException("Invalid image type");

        AppPaths.Initialize();

        string safeId = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(id)));

        return Path.Combine(
            AppPaths.Images, safeId + "-" + kind + ".png");
    }

    public static BitmapSource? Load(string id, string kind)
    {
        string path = GetPath(id, kind);

        if (!File.Exists(path))
            return null;

        using var stream = File.OpenRead(path);

        var image = new BitmapImage();

        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();

        return image;
    }

    public static void Import(
        string id, string kind, string source)
    {
        using var stream = File.OpenRead(source);

        if (stream.Length == 0 ||
            stream.Length > 15 * 1024 * 1024)
            throw new InvalidDataException(
                "Gorsel en fazla 15 MB olabilir.");

        var decoder = BitmapDecoder.Create(
            stream,
            BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.None);

        if (decoder is not PngBitmapDecoder &&
            decoder is not JpegBitmapDecoder)
            throw new InvalidDataException(
                "Sadece PNG ve JPEG desteklenir.");

        var frame = decoder.Frames[0];

        if (frame.PixelWidth > 4096 ||
            frame.PixelHeight > 4096)
            throw new InvalidDataException(
                "Gorsel boyutu en fazla 4096 piksel olabilir.");

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(frame));

        string destination = GetPath(id, kind);
        string temp = destination + "." +
            Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            using (var output = File.Create(temp))
                encoder.Save(output);

            File.Move(temp, destination, true);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }

    public static void Delete(string id, string kind)
    {
        string path = GetPath(id, kind);

        if (File.Exists(path))
            File.Delete(path);
    }
}