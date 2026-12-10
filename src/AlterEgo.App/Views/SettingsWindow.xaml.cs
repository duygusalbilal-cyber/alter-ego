using System;
using System.Windows;
using AlterEgo.Security;

namespace AlterEgo.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();

        try
        {
            Status.Text = string.IsNullOrEmpty(ApiKeyStore.Load())
                ? "API anahtari kayitli degil."
                : "API anahtari kayitli.";
        }
        catch
        {
            Status.Text = "Kayitli anahtar okunamadi.";
        }
    }

    private void SaveKey(object sender, RoutedEventArgs e)
    {
        try
        {
            ApiKeyStore.Save(KeyBox.Password);
            KeyBox.Clear();
            Status.Text = "Anahtar sifrelenerek kaydedildi.";
        }
        catch
        {
            Status.Text = "Anahtar kaydedilemedi.";
        }
    }

    private void DeleteKey(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(
            "API anahtari silinsin mi?", "Onay",
            MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;

        try
        {
            ApiKeyStore.Delete();
            KeyBox.Clear();
            Status.Text = "Anahtar silindi.";
        }
        catch
        {
            Status.Text = "Anahtar silinemedi.";
        }
    }
}