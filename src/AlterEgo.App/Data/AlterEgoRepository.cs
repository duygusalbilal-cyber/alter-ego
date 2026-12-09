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
        if (GetAllPersonas().Count == 0)
            AddPersona(new Persona { Name="Alter Ego Core", RoleTitle="İkinci Beyin", Tone="Net", SystemPrompt="Sen kullanıcının dijital ikinci beynisin." });
    }
    public int AddPersona(Persona p) {
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Personas(Name,RoleTitle,SystemPrompt,Tone,CreatedAt) VALUES($n,$r,$s,$t,$d); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", p.Name); cmd.Parameters.AddWithValue("$r", p.RoleTitle); cmd.Parameters.AddWithValue("$s", p.SystemPrompt); cmd.Parameters.AddWithValue("$t", p.Tone); cmd.Parameters.AddWithValue("$d", p.CreatedAt.ToString("O"));
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
    public List<Persona> GetAllPersonas() {
        var list = new List<Persona>(); using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id,Name,RoleTitle,SystemPrompt,Tone,CreatedAt FROM Personas ORDER BY Id;";
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new Persona { Id=r.GetInt32(0), Name=r.GetString(1), RoleTitle=r.GetString(2), SystemPrompt=r.GetString(3), Tone=r.GetString(4), CreatedAt=DateTime.Parse(r.GetString(5)) });
        return list;
    }
    public void DeletePersona(int id) {
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM Messages WHERE PersonaId=$id; DELETE FROM Memories WHERE PersonaId=$id; DELETE FROM Personas WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id); cmd.ExecuteNonQuery();
    }
    public void AddMessage(ChatMessage m) {
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Messages(PersonaId,Sender,Content,Timestamp) VALUES($p,$s,$c,$t);";
        cmd.Parameters.AddWithValue("$p", m.PersonaId); cmd.Parameters.AddWithValue("$s", m.Sender); cmd.Parameters.AddWithValue("$c", m.Content); cmd.Parameters.AddWithValue("$t", m.Timestamp.ToString("O"));
        cmd.ExecuteNonQuery();
    }
    public List<ChatMessage> GetMessages(int pid, int limit = 30) {
        var list = new List<ChatMessage>(); using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id,PersonaId,Sender,Content,Timestamp FROM Messages WHERE PersonaId=$p ORDER BY Id DESC LIMIT $l;";
        cmd.Parameters.AddWithValue("$p", pid); cmd.Parameters.AddWithValue("$l", limit);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new ChatMessage { Id=r.GetInt32(0), PersonaId=r.GetInt32(1), Sender=r.GetString(2), Content=r.GetString(3), Timestamp=DateTime.Parse(r.GetString(4)) });
        list.Reverse(); return list;
    }
    public void ClearMessages(int pid) {
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM Messages WHERE PersonaId=$p;"; cmd.Parameters.AddWithValue("$p", pid); cmd.ExecuteNonQuery();
    }
    public void AddMemoryFact(int pid, string fact) {
        if (string.IsNullOrWhiteSpace(fact)) return;
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Memories(PersonaId,Fact,UpdatedAt) VALUES($p,$f,$t);";
        cmd.Parameters.AddWithValue("$p", pid); cmd.Parameters.AddWithValue("$f", fact.Trim()); cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("O"));
        cmd.ExecuteNonQuery();
    }
    public List<MemoryFact> GetMemories(int pid) {
        var list = new List<MemoryFact>(); using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id,PersonaId,Fact,UpdatedAt FROM Memories WHERE PersonaId=$p ORDER BY Id DESC;";
        cmd.Parameters.AddWithValue("$p", pid); using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new MemoryFact { Id=r.GetInt32(0), PersonaId=r.GetInt32(1), Fact=r.GetString(2), UpdatedAt=DateTime.Parse(r.GetString(3)) });
        return list;
    }
    public void DeleteMemory(int id) {
        using var c = new SqliteConnection(_cs); c.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM Memories WHERE Id=$id;"; cmd.Parameters.AddWithValue("$id", id); cmd.ExecuteNonQuery();
    }
}
