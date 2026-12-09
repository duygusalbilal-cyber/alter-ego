namespace AlterEgo.App.Models;
public class Persona {
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string SystemPrompt { get; set; } = "";
    public string Tone { get; set; } = "Analitik";
    public int Creativity { get; set; } = 75;
    public int Empathy { get; set; } = 80;
    public int Intelligence { get; set; } = 90;
    public int Loyalty { get; set; } = 85;
    public string HairColor { get; set; } = "#38BDF8";
    public string EyeColor { get; set; } = "#22D3EE";
    public string OutfitColor { get; set; } = "#1E293B";
    public string AuraColor { get; set; } = "#0284C7";
    public string AvatarStyle { get; set; } = "Cyber";
    public string AvatarImagePath { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class ChatMessage {
    public int Id { get; set; }
    public int PersonaId { get; set; }
    public string Sender { get; set; } = "user";
    public string Content { get; set; } = "";
    public string InnerMonologue { get; set; } = "";
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
public class MemoryFact {
    public int Id { get; set; }
    public int PersonaId { get; set; }
    public string Fact { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
