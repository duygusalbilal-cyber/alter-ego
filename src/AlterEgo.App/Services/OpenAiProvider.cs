using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AlterEgo.Models;
using AlterEgo.Security;

namespace AlterEgo.Services;

public sealed class OpenAiProvider : IAiProvider
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(90)
    };

    public async Task<string> ReplyAsync(
        Character character,
        IReadOnlyList<ChatMessage> history,
        IReadOnlyList<MemoryEntry> memories,
        CancellationToken cancellationToken)
    {
        string key = ApiKeyStore.Load();

        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException(
                "API anahtari ayarlanmamis.");

        bool isGroq = key.StartsWith("gsk_", StringComparison.Ordinal);
        var systemPrompt = $"""
        Roleplay the following fictional character.
        Respond in Turkish unless the user requests another language.
        Never claim to be a real human.
        Name: {character.Name}
        Description: {character.Description}
        Personality: {character.Personality}
        Interests: {character.Interests}
        Speech style: {character.SpeechStyle}
        Background: {character.Background}
        Story: {character.Story}
        Relationship: {character.Relationship}
        User-approved memories:
        {string.Join("\n", memories.TakeLast(30).Select(m => m.Content))}
        """;

        var messages = new List<object>
        {
            new { role = "system", content = systemPrompt }
        };

        foreach (var message in history.TakeLast(30))
        {
            messages.Add(new
            {
                role = message.Role,
                content = message.Content
            });
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            isGroq
                ? "https://api.groq.com/openai/v1/chat/completions"
                : "https://api.openai.com/v1/chat/completions");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", key);

        request.Content = JsonContent.Create(new
        {
            model = isGroq ? "llama-3.3-70b-versatile" : "gpt-4.1-mini",
            messages,
            max_completion_tokens = 1000
        });

        using var response = await Client.SendAsync(
            request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new InvalidOperationException(
                "API anahtari gecersiz.");

        if ((int)response.StatusCode == 429)
            throw new InvalidOperationException(
                "API kotasi veya istek siniri asildi.");

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                $"AI servis hatasi: {(int)response.StatusCode}");

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(
                cancellationToken));

        var text = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidOperationException(
                "AI bos yanit verdi.");

        return text;
    }
}