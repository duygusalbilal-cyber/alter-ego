using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using AlterEgo.Models;
namespace AlterEgo.Data;
public sealed class CharacterRepository
{
 private readonly string connectionString;
 public CharacterRepository(string? path = null)
 {
  AppPaths.Initialize();
  connectionString = new SqliteConnectionStringBuilder { DataSource = path ?? AppPaths.Database, ForeignKeys = true }.ToString();
  using var c = Open();
  using var tx = c.BeginTransaction();
  using var cmd = c.CreateCommand(); cmd.Transaction = tx;
  cmd.CommandText = "PRAGMA user_version";
  var version = Convert.ToInt32(cmd.ExecuteScalar());
  if(version > 1) throw new InvalidOperationException("Unsupported database version");
  if(version == 0) {
   cmd.CommandText = """
   CREATE TABLE IF NOT EXISTS Characters(Id TEXT PRIMARY KEY, Name TEXT NOT NULL, Category TEXT NOT NULL, Payload TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
   CREATE TABLE IF NOT EXISTS Conversations(Id TEXT PRIMARY KEY, CharacterId TEXT NOT NULL REFERENCES Characters(Id) ON DELETE CASCADE, Title TEXT NOT NULL, CreatedAt TEXT NOT NULL);
   CREATE TABLE IF NOT EXISTS Messages(Id INTEGER PRIMARY KEY, ConversationId TEXT NOT NULL REFERENCES Conversations(Id) ON DELETE CASCADE, Role TEXT NOT NULL CHECK(Role IN ('user','assistant')), Content TEXT NOT NULL, CreatedAt TEXT NOT NULL);
   CREATE TABLE IF NOT EXISTS CharacterMemories(Id INTEGER PRIMARY KEY, CharacterId TEXT NOT NULL REFERENCES Characters(Id) ON DELETE CASCADE, Content TEXT NOT NULL);
   CREATE TABLE IF NOT EXISTS Favorites(CharacterId TEXT PRIMARY KEY REFERENCES Characters(Id) ON DELETE CASCADE);
   CREATE TABLE IF NOT EXISTS UserSettings(Key TEXT PRIMARY KEY, Value TEXT NOT NULL);
   CREATE TABLE IF NOT EXISTS ImportedCharacters(CharacterId TEXT PRIMARY KEY REFERENCES Characters(Id) ON DELETE CASCADE, ImportedAt TEXT NOT NULL);
   CREATE INDEX IF NOT EXISTS IX_Messages_Conversation ON Messages(ConversationId,Id);
   PRAGMA user_version=1;
   """;
   cmd.ExecuteNonQuery();
  }
  tx.Commit();
 }
 private SqliteConnection Open() { var c = new SqliteConnection(connectionString); c.Open(); return c; }
 private static string Now() => DateTime.UtcNow.ToString("O");
 private static SqliteCommand Command(SqliteConnection c,string sql,params (string,object)[] args) { var cmd=c.CreateCommand(); cmd.CommandText=sql; foreach(var (k,v) in args) cmd.Parameters.AddWithValue(k,v); return cmd; }
 private void Execute(string sql,params (string,object)[] args) { using var c=Open(); using var cmd=Command(c,sql,args); cmd.ExecuteNonQuery(); }
 public void Save(Character item) {
  if(string.IsNullOrWhiteSpace(item.Name)) throw new ArgumentException("Character name required");
  Execute("INSERT INTO Characters VALUES($id,$name,$category,$payload,$time) ON CONFLICT(Id) DO UPDATE SET Name=excluded.Name,Category=excluded.Category,Payload=excluded.Payload,UpdatedAt=excluded.UpdatedAt",("$id",item.Id),("$name",item.Name),("$category",item.Category),("$payload",JsonSerializer.Serialize(item)),("$time",Now()));
 }
 public List<Character> List(string search="",string category="",bool favorites=false) {
  using var c=Open(); using var cmd=Command(c,"SELECT Payload FROM Characters WHERE instr(lower(Name),lower($search))>0 AND ($category='' OR Category=$category) AND ($fav=0 OR Id IN (SELECT CharacterId FROM Favorites)) ORDER BY UpdatedAt DESC",("$search",search),("$category",category),("$fav",favorites?1:0));
  using var r=cmd.ExecuteReader(); var result=new List<Character>(); while(r.Read()) result.Add(JsonSerializer.Deserialize<Character>(r.GetString(0))!); return result;
 }
 public void Delete(string id)=>Execute("DELETE FROM Characters WHERE Id=$id",("$id",id));
 public void Favorite(string id,bool enabled)=>Execute(enabled?"INSERT OR IGNORE INTO Favorites VALUES($id)":"DELETE FROM Favorites WHERE CharacterId=$id",("$id",id));
 public string NewConversation(string characterId,string title) { var id=Guid.NewGuid().ToString("N"); Execute("INSERT INTO Conversations VALUES($id,$character,$title,$time)",("$id",id),("$character",characterId),("$title",title),("$time",Now())); return id; }
 public List<Conversation> Conversations(string characterId) { using var c=Open(); using var cmd=Command(c,"SELECT Id,CharacterId,Title,CreatedAt FROM Conversations WHERE CharacterId=$id ORDER BY CreatedAt DESC",("$id",characterId)); using var r=cmd.ExecuteReader(); var list=new List<Conversation>(); while(r.Read()) list.Add(new(r.GetString(0),r.GetString(1),r.GetString(2),r.GetString(3))); return list; }
 public void DeleteConversation(string id)=>Execute("DELETE FROM Conversations WHERE Id=$id",("$id",id));
 public void AddMessage(string id,string role,string content)=>Execute("INSERT INTO Messages(ConversationId,Role,Content,CreatedAt) VALUES($id,$role,$content,$time)",("$id",id),("$role",role),("$content",content),("$time",Now()));
 public List<ChatMessage> Messages(string id) { using var c=Open(); using var cmd=Command(c,"SELECT Id,Role,Content,CreatedAt FROM Messages WHERE ConversationId=$id ORDER BY Id",("$id",id)); using var r=cmd.ExecuteReader(); var list=new List<ChatMessage>(); while(r.Read()) list.Add(new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3))); return list; }
 public void AddMemory(string id,string content,bool approved) { if(!approved) throw new InvalidOperationException("Consent required"); Execute("INSERT INTO CharacterMemories(CharacterId,Content) VALUES($id,$content)",("$id",id),("$content",content)); }
 public List<MemoryEntry> Memories(string id) { using var c=Open(); using var cmd=Command(c,"SELECT Id,Content FROM CharacterMemories WHERE CharacterId=$id ORDER BY Id",("$id",id)); using var r=cmd.ExecuteReader(); var list=new List<MemoryEntry>(); while(r.Read()) list.Add(new(r.GetInt64(0),r.GetString(1))); return list; }
 public void UpdateMemory(string characterId,long id,string content)=>Execute("UPDATE CharacterMemories SET Content=$content WHERE CharacterId=$character AND Id=$id",("$character",characterId),("$id",id),("$content",content));
 public void DeleteMemory(string characterId,long id)=>Execute("DELETE FROM CharacterMemories WHERE CharacterId=$character AND Id=$id",("$character",characterId),("$id",id));
 public void ClearMemories(string id)=>Execute("DELETE FROM CharacterMemories WHERE CharacterId=$id",("$id",id));
}