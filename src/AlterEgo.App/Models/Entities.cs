namespace AlterEgo.App.Models;
public class Persona {
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string AgeRange { get; set; } = "22-26";
    public string RoleTitle { get; set; } = "";
    public string Appearance { get; set; } = "Neon siber zırh, parlak menekşe gözler";
    public string Outfit { get; set; } = "Koyu Mor Holografik Ceket";
    public string Interests { get; set; } = "Yapay zekâ, bilim kurgu, siber güvenlik";
    public string Backstory { get; set; } = "Dijital evrende kullanıcıya rehberlik etmek için tasarlanmış gelişmiş yapay zekâ.";
    public string SystemPrompt { get; set; } = "";
    public string Tone { get; set; } = "Doğal, Zeki ve Esprili";
    public int Creativity { get; set; } = 82;
    public int Empathy { get; set; } = 85;
    public int Intelligence { get; set; } = 92;
    public int Loyalty { get; set; } = 90;
    public bool AllowMemory { get; set; } = true;
    public string HairColor { get; set; } = "#A855F7";
    public string EyeColor { get; set; } = "#38BDF8";
    public string OutfitColor { get; set; } = "#1E1B4B";
    public string AuraColor { get; set; } = "#9333EA";
    public string AvatarStyle { get; set; } = "CyberViolet";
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
