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
        string[] alters = {
            "ALTER TABLE Personas ADD COLUMN Creativity INTEGER DEFAULT 80;", "ALTER TABLE Personas ADD COLUMN Empathy INTEGER DEFAULT 85;",
            "ALTER TABLE Personas ADD COLUMN Intelligence INTEGER DEFAULT 90;", "ALTER TABLE Personas ADD COLUMN Loyalty INTEGER DEFAULT 90;",
            "ALTER TABLE Personas ADD COLUMN HairColor TEXT DEFAULT '#A855F7';", "ALTER TABLE Personas ADD COLUMN EyeColor TEXT DEFAULT '#38BDF8';",
            "ALTER TABLE Personas ADD COLUMN OutfitColor TEXT DEFAULT '#1E1B4B';", "ALTER TABLE Personas ADD COLUMN AuraColor TEXT DEFAULT '#9333EA';",
            "ALTER TABLE Personas ADD COLUMN AvatarStyle TEXT DEFAULT 'CyberViolet';", "ALTER TABLE Personas ADD COLUMN AvatarImagePath TEXT DEFAULT '';",
            "ALTER TABLE Personas ADD COLUMN AgeRange TEXT DEFAULT '22-26';", "ALTER TABLE Personas ADD COLUMN Appearance TEXT DEFAULT '';",
            "ALTER TABLE Personas ADD COLUMN Outfit TEXT DEFAULT '';", "ALTER TABLE Personas ADD COLUMN Interests TEXT DEFAULT '';",
            "ALTER TABLE Personas ADD COLUMN Backstory TEXT DEFAULT '';", "ALTER TABLE Personas ADD COLUMN AllowMemory INTEGER DEFAULT 1;",
            "ALTER TABLE Messages ADD COLUMN InnerMonologue TEXT DEFAULT '';"
        };
        foreach (var s in alters) { try { using var ac = c.CreateCommand(); ac.CommandText = s; ac.ExecuteNonQuery(); } catch { } }
        if (GetAllPersonas().Count == 0) {
            AddPersona(new Persona { Name="NOVA", AgeRange="23-27", RoleTitle="Siber Stratejist & Yoldaş", Tone="Zeki, Esprili ve Kararlı", Appearance="Neon mor vurgulu saçlar, elektrik mavisi gözler", Outfit="Koyu Mor Holografik Ceket", Interests="Yapay zekâ, oyun stratejileri, bilim kurgu", Backstory="Neon City ağından gelen dijital ikinci beyin.", Creativity=82, Empathy=86, Intelligence=95, Loyalty=94, SystemPrompt="Sen kullanıcının dijital ikinci beyni ve siber yoldaşısın." });
            AddPersona(new Persona { Name="LUNA", AgeRange="20-24", RoleTitle="Hikâye Anlatıcısı & Rol Yapma Rehberi", Tone="Gizemli, Sıcak ve Yaratıcı", Appearance="Gümüş-mor parıltılı saçlar, yıldız ışığı gözler", Outfit="Astral Siyah-Mor Pelerin", Interests="Fantastik edebiyat, mitoloji, müzik", Backstory="Yıldızlararası arşivlerin koruyucusu.", Creativity=95, Empathy=92, Intelligence=88, Loyalty=91, SystemPrompt="Sen büyüleyici hikâyeler anlatan ve rol yapma deneyimi sunan yaratıcı yoldaşsın." });
        }
    }
    public int AddPersona(Persona p) {
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Personas(Name,AgeRange,RoleTitle,Appearance,Outfit,Interests,Backstory,SystemPrompt,Tone,Creativity,Empathy,Intelligence,Loyalty,AllowMemory,AuraColor,AvatarImagePath,CreatedAt) VALUES($n,$ag,$r,$ap,$ou,$in,$bs,$s,$t,$cr,$em,$iq,$lo,$am,$ac,$img,$d); SELECT last_insert_rowid();";
        Bind(cmd, p); cmd.Parameters.AddWithValue("$d", p.CreatedAt.ToString("O"));
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
    public void UpdatePersona(Persona p) {
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE Personas SET Name=$n,AgeRange=$ag,RoleTitle=$r,Appearance=$ap,Outfit=$ou,Interests=$in,Backstory=$bs,SystemPrompt=$s,Tone=$t,Creativity=$cr,Empathy=$em,Intelligence=$iq,Loyalty=$lo,AllowMemory=$am,AuraColor=$ac,AvatarImagePath=$img WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", p.Id); Bind(cmd, p); cmd.ExecuteNonQuery();
    }
    private static void Bind(SqliteCommand cmd, Persona p) {
        cmd.Parameters.AddWithValue("$n", p.Name); cmd.Parameters.AddWithValue("$ag", p.AgeRange); cmd.Parameters.AddWithValue("$r", p.RoleTitle);
        cmd.Parameters.AddWithValue("$ap", p.Appearance); cmd.Parameters.AddWithValue("$ou", p.Outfit); cmd.Parameters.AddWithValue("$in", p.Interests);
        cmd.Parameters.AddWithValue("$bs", p.Backstory); cmd.Parameters.AddWithValue("$s", p.SystemPrompt); cmd.Parameters.AddWithValue("$t", p.Tone);
        cmd.Parameters.AddWithValue("$cr", p.Creativity); cmd.Parameters.AddWithValue("$em", p.Empathy); cmd.Parameters.AddWithValue("$iq", p.Intelligence);
        cmd.Parameters.AddWithValue("$lo", p.Loyalty); cmd.Parameters.AddWithValue("$am", p.AllowMemory ? 1 : 0);
        cmd.Parameters.AddWithValue("$ac", p.AuraColor); cmd.Parameters.AddWithValue("$img", p.AvatarImagePath ?? "");
    }
    public List<Persona> GetAllPersonas() {
        var list = new List<Persona>(); using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id,Name,AgeRange,RoleTitle,Appearance,Outfit,Interests,Backstory,SystemPrompt,Tone,Creativity,Empathy,Intelligence,Loyalty,AllowMemory,AuraColor,AvatarImagePath,CreatedAt FROM Personas ORDER BY Id;";
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new Persona { Id=r.GetInt32(0), Name=r.GetString(1), AgeRange=r.IsDBNull(2)?"22-26":r.GetString(2), RoleTitle=r.GetString(3), Appearance=r.IsDBNull(4)?"":r.GetString(4), Outfit=r.IsDBNull(5)?"":r.GetString(5), Interests=r.IsDBNull(6)?"":r.GetString(6), Backstory=r.IsDBNull(7)?"":r.GetString(7), SystemPrompt=r.GetString(8), Tone=r.GetString(9), Creativity=r.IsDBNull(10)?80:r.GetInt32(10), Empathy=r.IsDBNull(11)?85:r.GetInt32(11), Intelligence=r.IsDBNull(12)?90:r.GetInt32(12), Loyalty=r.IsDBNull(13)?90:r.GetInt32(13), AllowMemory=r.IsDBNull(14)||r.GetInt32(14)==1, AuraColor=r.IsDBNull(15)?"#A855F7":r.GetString(15), AvatarImagePath=r.IsDBNull(16)?"":r.GetString(16), CreatedAt=DateTime.Parse(r.GetString(17)) });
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
