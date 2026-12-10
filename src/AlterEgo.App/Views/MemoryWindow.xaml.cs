using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AlterEgo.Models;
using AlterEgo.Services;

namespace AlterEgo.Views;

public partial class MemoryWindow : Window
{
    private readonly Character character;
    private readonly MemoryService service = new();

    public MemoryWindow(Character item)
    {
        character = item;
        InitializeComponent();

        CharacterTitle.Text = item.Name;
        Reload();
    }

    private void Execute(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException ex)
        {
            Status.Text = ex.Message;
        }
        catch (InvalidOperationException ex)
        {
            Status.Text = ex.Message;
        }
        catch
        {
            Status.Text =
                "Hafiza islemi tamamlanamadi. Veritabani kontrol edilmeli.";
        }
    }

    private void Reload()
    {
        Execute(() =>
        {
            var items = service.List(character.Id);
            MemoryList.ItemsSource = items.Where(x => x.Content.Contains(MemorySearch.Text, StringComparison.CurrentCultureIgnoreCase)).ToList();
            Status.Text = $"{items.Count} hafiza kaydi.";
        });
    }

    private void SearchMemory(object sender, TextChangedEventArgs e) { if (IsLoaded) Reload(); }

    private void ResetInput()
    {
        MemoryInput.Clear();
        Consent.IsChecked = false;
        MemoryList.SelectedItem = null;
    }

    private void SelectMemory(
        object sender, SelectionChangedEventArgs e)
    {
        if (MemoryList.SelectedItem is StoredMemory memory)
        {
            MemoryInput.Text = memory.Content;
            Consent.IsChecked = false;
        }
    }

    private void AddMemory(object sender, RoutedEventArgs e)
    {
        Execute(() =>
        {
            service.Add(
                character.Id,
                MemoryInput.Text,
                Consent.IsChecked == true);

            ResetInput();
            Reload();
        });
    }

    private void EditMemory(object sender, RoutedEventArgs e)
    {
        if (MemoryList.SelectedItem is not StoredMemory memory)
        {
            Status.Text = "Once bir kayit secin.";
            return;
        }

        Execute(() =>
        {
            service.Update(
                character.Id,
                memory.Id,
                MemoryInput.Text,
                Consent.IsChecked == true);

            ResetInput();
            Reload();
        });
    }

    private void DeleteMemory(object sender, RoutedEventArgs e)
    {
        if (MemoryList.SelectedItem is not StoredMemory memory)
            return;

        if (MessageBox.Show(
            "Secili hafiza kaydi silinsin mi?",
            "Onay",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        Execute(() =>
        {
            service.Delete(character.Id, memory.Id);
            ResetInput();
            Reload();
        });
    }

    private void ClearMemory(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(
            "Bu karakterin tum hafiza kayitlari silinsin mi?",
            "Hafizayi temizle",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        Execute(() =>
        {
            service.Clear(character.Id);
            ResetInput();
            Reload();
        });
    }
}