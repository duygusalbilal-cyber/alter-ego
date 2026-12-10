using System;
using System.Windows;
using Microsoft.Win32;
using AlterEgo.Models;
using AlterEgo.Services;

namespace AlterEgo.Views;

public partial class CustomizationWindow : Window
{
    private readonly Character character;

    public CustomizationWindow(Character item)
    {
        character = item;
        InitializeComponent();

        CharacterTitle.Text = item.Name;
        Reload();
    }

    private void Reload()
    {
        try
        {
            AvatarPreview.Source =
                CharacterImageService.Load(character.Id, "avatar");

            CoverPreview.Source =
                CharacterImageService.Load(character.Id, "cover");

            Status.Text = "Karakter gorselleri hazir.";
        }
        catch
        {
            Status.Text = "Gorseller okunamadi.";
        }
    }

    private void Upload(string kind)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "PNG ve JPEG|*.png;*.jpg;*.jpeg",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            CharacterImageService.Import(
                character.Id, kind, dialog.FileName);

            Reload();
            Status.Text = "Gorsel kaydedildi.";
        }
        catch
        {
            Status.Text =
                "Gorsel yuklenemedi. Dosya turunu ve boyutunu kontrol edin.";
        }
    }

    private void Remove(string kind)
    {
        if (MessageBox.Show(
            "Gorsel silinsin mi?", "Onay",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            CharacterImageService.Delete(character.Id, kind);
            Reload();
        }
        catch
        {
            Status.Text = "Gorsel silinemedi.";
        }
    }

    private void UploadAvatar(object s, RoutedEventArgs e)
        => Upload("avatar");

    private void UploadCover(object s, RoutedEventArgs e)
        => Upload("cover");

    private void DeleteAvatar(object s, RoutedEventArgs e)
        => Remove("avatar");

    private void DeleteCover(object s, RoutedEventArgs e)
        => Remove("cover");
}