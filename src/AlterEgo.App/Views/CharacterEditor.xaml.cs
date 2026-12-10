using System.Windows;
using System.Windows.Controls;
using AlterEgo.Models;
namespace AlterEgo.Views;
public partial class CharacterEditor : Window
{
 public Character Item {get;}
 private int step;
 private readonly Dictionary<string,TextBox> inputs = new();
 private readonly (string Label,string Property)[][] pages = [
 [("Karakter adı","Name"),("Yaş aralığı","AgeRange"),("Cinsiyet sunumu","Gender"),("Tür (Gerçekçi insan / Anime / Fantastik / Bilim kurgu / Özgün)","Category"),("Açıklama","Description")],
 [("Görünüm","Appearance"),("Saç stili","Hair"),("Göz rengi","Eyes"),("Kıyafet","Clothing")],
 [("Kişilik","Personality"),("İlgi alanları","Interests"),("Konuşma tarzı","SpeechStyle"),("Geçmiş","Background"),("Hikâye","Story"),("İlişki biçimi","Relationship")]];
 public CharacterEditor(Character item) { InitializeComponent(); Item=item; Render(); }
 private void Render() { StepProgress.Value=step+1; Fields.Children.Clear(); inputs.Clear(); Heading.Text=$"Adım {step+1}/3 — {new[]{"Kimlik","Görünüm","Kişilik ve hikâye"}[step]}"; NextButton.Content=step==2?"Kaydet":"İleri"; foreach(var (label,prop) in pages[step]) { Fields.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,10,0,4),TextWrapping=TextWrapping.Wrap}); var box=new TextBox{Text=(string?)typeof(Character).GetProperty(prop)!.GetValue(Item)??"",TextWrapping=TextWrapping.Wrap,AcceptsReturn=prop!="Name",MinHeight=38,MaxLength=8000}; inputs[prop]=box; Fields.Children.Add(box); } }
 private void Capture() { foreach(var pair in inputs) typeof(Character).GetProperty(pair.Key)!.SetValue(Item,pair.Value.Text.Trim()); }
 private void Back(object s,RoutedEventArgs e) { Capture(); if(step>0){step--;Render();} }
 private void Next(object s,RoutedEventArgs e) { Capture(); if(string.IsNullOrWhiteSpace(Item.Name)){MessageBox.Show("Karakter adı zorunludur.");return;} if(step<2){step++;Render();}else DialogResult=true; }
}