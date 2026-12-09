using System.IO;
using AlterEgo.App.Data;
using AlterEgo.App.Models;
using AlterEgo.App.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AlterEgo.Tests;
public class AlterEgoCoreTests {
    [Fact]
    public void Repository_ShouldCreatePersonaMemoryAndMessages() {
        var dbFile = Path.Combine(Path.GetTempPath(), $"ae_{Guid.NewGuid():N}.db");
        try {
            var repo = new AlterEgoRepository(dbFile);
            int id = repo.AddPersona(new Persona { Name = "TestBot", RoleTitle = "QA", Tone = "Net", SystemPrompt = "Test" });
            repo.AddMemoryFact(id, "Kullanıcı C# kullanıyor");
            repo.AddMessage(new ChatMessage { PersonaId = id, Sender = "user", Content = "Merhaba" });
            Assert.Single(repo.GetMemories(id));
            Assert.Single(repo.GetMessages(id));
        } finally {
            SqliteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            try { if (File.Exists(dbFile)) File.Delete(dbFile); } catch { }
        }
    }

    [Fact]
    public void SecureSettings_ShouldEncryptAndDecryptApiKey() {
        var dir = Path.Combine(Path.GetTempPath(), $"ae_sec_{Guid.NewGuid():N}");
        try {
            var svc = new SecureSettingsService(dir);
            svc.SaveApiKey("AIzaTestSecretKey123");
            Assert.True(svc.HasApiKey());
            Assert.Equal("AIzaTestSecretKey123", svc.LoadApiKey());
        } finally { try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void GeminiService_ShouldIncludeMemoriesInSystemInstruction() {
        var ai = new GeminiChatService();
        var prompt = ai.BuildSystemInstruction(
            new Persona { Name = "Neo", RoleTitle = "Asistan", Tone = "Kısa", SystemPrompt = "Yardım et" },
            new[] { new MemoryFact { Fact = "180Hz monitör kullanıyor" } });
        Assert.Contains("180Hz monitör kullanıyor", prompt);
    }
}
