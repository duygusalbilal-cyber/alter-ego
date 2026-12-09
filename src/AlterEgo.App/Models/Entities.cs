namespace AlterEgo.App.Models;
public class Persona {
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string SystemPrompt { get; set; } = "";
    public string Tone { get; set; } = "Analitik";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class ChatMessage {
    public int Id { get; set; }
    public int PersonaId { get; set; }
    public string Sender { get; set; } = "user";
    public string Content { get; set; } = "";
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
public class MemoryFact {
    public int Id { get; set; }
    public int PersonaId { get; set; }
    public string Fact { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
