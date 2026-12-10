using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using AlterEgo.Models;

namespace AlterEgo.Services;

public interface IAiProvider
{
    Task<string> ReplyAsync(
        Character character,
        IReadOnlyList<ChatMessage> history,
        IReadOnlyList<MemoryEntry> memories,
        CancellationToken cancellationToken);
}