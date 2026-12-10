namespace AlterEgo.Models;
public sealed class Character
{
 public string Id { get; set; } = Guid.NewGuid().ToString("N");
 public string Name { get; set; } = "";
 public string AgeRange { get; set; } = "";
 public string Gender { get; set; } = "";
 public string Category { get; set; } = "";
 public string Appearance { get; set; } = "";
 public string Hair { get; set; } = "";
 public string Eyes { get; set; } = "";
 public string Clothing { get; set; } = "";
 public string Personality { get; set; } = "";
 public string Interests { get; set; } = "";
 public string SpeechStyle { get; set; } = "";
 public string Background { get; set; } = "";
 public string Story { get; set; } = "";
 public string Relationship { get; set; } = "";
 public string Description { get; set; } = "";
 public string Avatar { get; set; } = "";
 public string Cover { get; set; } = "";
 public string Theme { get; set; } = "Default";
 public override string ToString() => Name;
}
public sealed record ChatMessage(long Id,string Role,string Content,string CreatedAt);
public sealed record Conversation(string Id,string CharacterId,string Title,string CreatedAt);
public sealed record MemoryEntry(long Id,string Content);