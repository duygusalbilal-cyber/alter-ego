using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using AlterEgo.Data;
using AlterEgo.Models;
using AlterEgo.Views;
using Microsoft.Win32;
namespace AlterEgo;
public partial class MainWindow : Window
{
 private readonly CharacterRepository repo=new();
 private bool favorites;
 public MainWindow()
{
    InitializeComponent();
    Refresh();

    Activated += (_, _) =>
    {
        var id = Selected?.Id;
        Run(() =>
        {
            Refresh();
            if (id != null)
            {
                foreach (var item in Library.Items)
                {
                    if (item is Character character &&
                        character.Id == id)
                    {
                        Library.SelectedItem = item;
                        break;
                    }
                }
            }
        });
    };
}
 private Character? Selected=>Library.SelectedItem as Character;
 private void Run(Action action){try{action();}catch(Exception){MessageBox.Show("İşlem tamamlanamadı. Dosya veya veri ayarlarını kontrol edin.","ALTER EGO");}}
 private void Refresh(){if(Library!=null) Library.ItemsSource=repo.List(Search.Text.Trim(),Category.Text.Trim(),favorites);}
 private void Filter(object s,TextChangedEventArgs e){if(IsLoaded)Run(Refresh);}
 private void All(object s,RoutedEventArgs e){favorites=false;Heading.Text="Karakter kütüphanesi";Run(Refresh);}
 private void Favorites(object s,RoutedEventArgs e){favorites=true;Heading.Text="Favoriler";Run(Refresh);}
 private static Character Copy(Character c)=>JsonSerializer.Deserialize<Character>(JsonSerializer.Serialize(c))!;
 private void OpenEditor(Character c){var editor=new CharacterEditor(c){Owner=this};if(editor.ShowDialog()==true){repo.Save(editor.Item);Refresh();}}
 private void Create(object s,RoutedEventArgs e)=>Run(()=>OpenEditor(new Character()));
 private void Edit(object s,RoutedEventArgs e)=>Run(()=>{if(Selected is {} c)OpenEditor(Copy(c));});
 private void Duplicate(object s,RoutedEventArgs e)=>Run(()=>{if(Selected is {} c){var copy=Copy(c);copy.Id=Guid.NewGuid().ToString("N");copy.Name+=" (Kopya)";repo.Save(copy);Refresh();}});
 private void AddFavorite(object s,RoutedEventArgs e)=>Run(()=>{if(Selected is {} c){repo.Favorite(c.Id,true);Refresh();}});
 private void RemoveFavorite(object s,RoutedEventArgs e)=>Run(()=>{if(Selected is {} c){repo.Favorite(c.Id,false);Refresh();}});
 private void Delete(object s,RoutedEventArgs e)=>Run(()=>{if(Selected is {} c && MessageBox.Show("Karakter, sohbetleri ve hafızası silinsin mi?","Onay",MessageBoxButton.YesNo)==MessageBoxResult.Yes){repo.Delete(c.Id);Refresh();}});
 private void Export(object s,RoutedEventArgs e)=>Run(()=>{if(Selected is not {} c)return;var d=new SaveFileDialog{Filter="JSON|*.json",FileName="character.json"};if(d.ShowDialog()==true){var copy=Copy(c);copy.Avatar="";copy.Cover="";File.WriteAllText(d.FileName,JsonSerializer.Serialize(copy,new JsonSerializerOptions{WriteIndented=true}));}});
 private void Import(object s,RoutedEventArgs e)=>Run(()=>{var d=new OpenFileDialog{Filter="JSON|*.json"};if(d.ShowDialog()!=true)return;if(new FileInfo(d.FileName).Length>1024*1024)throw new InvalidDataException();var c=JsonSerializer.Deserialize<Character>(File.ReadAllText(d.FileName))??throw new InvalidDataException();c.Id=Guid.NewGuid().ToString("N");c.Avatar="";c.Cover="";OpenEditor(c);});
}