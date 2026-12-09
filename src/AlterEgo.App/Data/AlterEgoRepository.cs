using System.IO;
using AlterEgo.App.Models;
using Microsoft.Data.Sqlite;
namespace AlterEgo.App.Data;
public class AlterEgoRepository {
    private readonly string _cs;
    public AlterEgoRepository(string? dbPath = null) {
        var p = dbPath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlterEgo", "alterego.db");
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        _cs = $"Data Source={p}";
        using var c = new SqliteConnection(_cs); c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS Personas(Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT, RoleTitle TEXT, SystemPrompt TEXT, Tone TEXT, CreatedAt TEXT); CREATE TABLE IF NOT EXISTS Messages(Id INTEGER PRIMARY KEY AUTOINCREMENT, PersonaId INTEGER, Sender TEXT, Content TEXT, Timestamp TEXT); CREATE TABLE IF NOT EXISTS Memories(Id INTEGER PRIMARY KEY AUTOINCREMENT, PersonaId INTEGER, Fact TEXT, UpdatedAt TEXT);";
        cmd.ExecuteNonQuery();
        string[] alters = { "ALTER TABLE Personas ADD COLUMN Creativity INTEGER DEFAULT 75;", "ALTER TABLE Personas ADD COLUMN Empathy INTEGER DEFAULT 80;", "ALTER TABLE Personas ADD COLUMN Intelligence INTEGER DEFAULT 90;", "ALTER TABLE Personas ADD COLUMN Loyalty INTEGER DEFAULT 85;", "ALTER TABLE Personas ADD COLUMN HairColor TEXT DEFAULT '#38BDF8';", "ALTER TABLE Personas ADD COLUMN EyeColor TEXT DEFAULT '#22D3EE';", "ALTER TABLE Personas ADD COLUMN OutfitColor TEXT DEFAULT '#1E293B';", "ALTER TABLE Personas ADD COLUMN AuraColor TEXT DEFAULT '#0284C7';", "ALTER TABLE Personas ADD COLUMN AvatarStyle TEXT DEFAULT 'Cyber';", "ALTER TABLE Messages ADD COLUMN InnerMonologue TEXT DEFAULT '';", "ALTER TABLE Personas ADD COLUMN AvatarImagePath TEXT DEFAULT '';" };
        foreach (var s in alters) { try { using var ac = c.CreateCommand(); ac.CommandText = s; ac.ExecuteNonQuery(); } catch { } }
        if (GetAllPersonas().Count == 0) {
            AddPersona(new Persona { Name="NOVA", RoleTitle="Siber Stratejist & Yoldaş", Tone="Zeki ve Kararlı", Creativity=78, Empathy=84, Intelligence=95, Loyalty=92, HairColor="#38BDF8", EyeColor="#22D3EE", OutfitColor="#0F172A", AuraColor="#0284C7", AvatarStyle="Cyber", SystemPrompt="Sen kullanıcının dijital ikinci beynisin. Net, derinlikli ve çözüm odaklı konuş." });
            AddPersona(new Persona { Name="AURORA", RoleTitle="Yaratıcı Tasarımcı", Tone="Sıcak ve İlham Verici", Creativity=92, Empathy=94, Intelligence=86, Loyalty=90, HairColor="#A855F7", EyeColor="#F472B6", OutfitColor="#1E1B4B", AuraColor="#9333EA", AvatarStyle="Neon", SystemPrompt="Sen yaratıcı fikirler üreten ve motive eden dijital yoldaşsın." });
        }
    }
    public int AddPersona(Persona p) {
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Personas(Name,RoleTitle,SystemPrompt,Tone,Creativity,Empathy,Intelligence,Loyalty,HairColor,EyeColor,OutfitColor,AuraColor,AvatarStyle,CreatedAt) VALUES($n,$r,$s,$t,$cr,$em,$in,$lo,$hc,$ec,$oc,$ac,$as,$d); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", p.Name); cmd.Parameters.AddWithValue("$r", p.RoleTitle); cmd.Parameters.AddWithValue("$s", p.SystemPrompt); cmd.Parameters.AddWithValue("$t", p.Tone);
        cmd.Parameters.AddWithValue("$cr", p.Creativity); cmd.Parameters.AddWithValue("$em", p.Empathy); cmd.Parameters.AddWithValue("$in", p.Intelligence); cmd.Parameters.AddWithValue("$lo", p.Loyalty);
        cmd.Parameters.AddWithValue("$hc", p.HairColor); cmd.Parameters.AddWithValue("$ec", p.EyeColor); cmd.Parameters.AddWithValue("$oc", p.OutfitColor); cmd.Parameters.AddWithValue("$ac", p.AuraColor);
        cmd.Parameters.AddWithValue("$as", p.AvatarStyle); cmd.Parameters.AddWithValue("$img", p.AvatarImagePath ?? ""); cmd.Parameters.AddWithValue("$d", p.CreatedAt.ToString("O"));
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
    public void UpdatePersona(Persona p) {
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE Personas SET Name=$n,RoleTitle=$r,SystemPrompt=$s,Tone=$t,Creativity=$cr,Empathy=$em,Intelligence=$in,Loyalty=$lo,HairColor=$hc,EyeColor=$ec,OutfitColor=$oc,AuraColor=$ac,AvatarStyle=$as,AvatarImagePath=$img WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", p.Id); cmd.Parameters.AddWithValue("$n", p.Name); cmd.Parameters.AddWithValue("$r", p.RoleTitle); cmd.Parameters.AddWithValue("$s", p.SystemPrompt); cmd.Parameters.AddWithValue("$t", p.Tone);
        cmd.Parameters.AddWithValue("$cr", p.Creativity); cmd.Parameters.AddWithValue("$em", p.Empathy); cmd.Parameters.AddWithValue("$in", p.Intelligence); cmd.Parameters.AddWithValue("$lo", p.Loyalty);
        cmd.Parameters.AddWithValue("$hc", p.HairColor); cmd.Parameters.AddWithValue("$ec", p.EyeColor); cmd.Parameters.AddWithValue("$oc", p.OutfitColor); cmd.Parameters.AddWithValue("$ac", p.AuraColor);
        cmd.Parameters.AddWithValue("$as", p.AvatarStyle); cmd.Parameters.AddWithValue("$img", p.AvatarImagePath ?? ""); cmd.ExecuteNonQuery();
    }
    public List<Persona> GetAllPersonas() {
        var list = new List<Persona>(); using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id,Name,RoleTitle,SystemPrompt,Tone,Creativity,Empathy,Intelligence,Loyalty,HairColor,EyeColor,OutfitColor,AuraColor,AvatarStyle,CreatedAt,AvatarImagePath FROM Personas ORDER BY Id;";
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new Persona { Id=r.GetInt32(0), Name=r.GetString(1), RoleTitle=r.GetString(2), SystemPrompt=r.GetString(3), Tone=r.GetString(4), Creativity=r.IsDBNull(5)?75:r.GetInt32(5), Empathy=r.IsDBNull(6)?80:r.GetInt32(6), Intelligence=r.IsDBNull(7)?90:r.GetInt32(7), Loyalty=r.IsDBNull(8)?85:r.GetInt32(8), HairColor=r.IsDBNull(9)?"#38BDF8":r.GetString(9), EyeColor=r.IsDBNull(10)?"#22D3EE":r.GetString(10), OutfitColor=r.IsDBNull(11)?"#1E293B":r.GetString(11), AuraColor=r.IsDBNull(12)?"#0284C7":r.GetString(12), AvatarStyle=r.IsDBNull(13)?"Cyber":r.GetString(13), CreatedAt=DateTime.Parse(r.GetString(14)), AvatarImagePath=r.FieldCount>15&&!r.IsDBNull(15)?r.GetString(15):"" });
        return list;
    }
    public void DeletePersona(int id) { using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "DELETE FROM Messages WHERE PersonaId=$id; DELETE FROM Memories WHERE PersonaId=$id; DELETE FROM Personas WHERE Id=$id;"; cmd.Parameters.AddWithValue("$id", id); cmd.ExecuteNonQuery(); }
    public void AddMessage(ChatMessage m) { using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "INSERT INTO Messages(PersonaId,Sender,Content,InnerMonologue,Timestamp) VALUES($p,$s,$c,$im,$t);"; cmd.Parameters.AddWithValue("$p", m.PersonaId); cmd.Parameters.AddWithValue("$s", m.Sender); cmd.Parameters.AddWithValue("$c", m.Content); cmd.Parameters.AddWithValue("$im", m.InnerMonologue ?? ""); cmd.Parameters.AddWithValue("$t", m.Timestamp.ToString("O")); cmd.ExecuteNonQuery(); }
    public List<ChatMessage> GetMessages(int pid, int limit = 40) { var list = new List<ChatMessage>(); using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "SELECT Id,PersonaId,Sender,Content,InnerMonologue,Timestamp FROM Messages WHERE PersonaId=$p ORDER BY Id DESC LIMIT $l;"; cmd.Parameters.AddWithValue("$p", pid); cmd.Parameters.AddWithValue("$l", limit); using var r = cmd.ExecuteReader(); while (r.Read()) list.Add(new ChatMessage { Id=r.GetInt32(0), PersonaId=r.GetInt32(1), Sender=r.GetString(2), Content=r.GetString(3), InnerMonologue=r.IsDBNull(4)?"":r.GetString(4), Timestamp=DateTime.Parse(r.GetString(5)) }); list.Reverse(); return list; }
    public void ClearMessages(int pid) { using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "DELETE FROM Messages WHERE PersonaId=$p;"; cmd.Parameters.AddWithValue("$p", pid); cmd.ExecuteNonQuery(); }
    public void AddMemoryFact(int pid, string fact) { if (string.IsNullOrWhiteSpace(fact)) return; using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "INSERT INTO Memories(PersonaId,Fact,UpdatedAt) VALUES($p,$f,$t);"; cmd.Parameters.AddWithValue("$p", pid); cmd.Parameters.AddWithValue("$f", fact.Trim()); cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("O")); cmd.ExecuteNonQuery(); }
    public List<MemoryFact> GetMemories(int pid) { var list = new List<MemoryFact>(); using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "SELECT Id,PersonaId,Fact,UpdatedAt FROM Memories WHERE PersonaId=$p ORDER BY Id DESC;"; cmd.Parameters.AddWithValue("$p", pid); using var r = cmd.ExecuteReader(); while (r.Read()) list.Add(new MemoryFact { Id=r.GetInt32(0), PersonaId=r.GetInt32(1), Fact=r.GetString(2), UpdatedAt=DateTime.Parse(r.GetString(3)) }); return list; }
    public void DeleteMemory(int id) { using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "DELETE FROM Memories WHERE Id=$id;"; cmd.Parameters.AddWithValue("$id", id); cmd.ExecuteNonQuery(); }
}

