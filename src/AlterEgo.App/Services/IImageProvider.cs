using System.Threading;
using System.Threading.Tasks;

namespace AlterEgo.Services;

public interface IImageProvider
{
    Task<byte[]> GenerateAsync(
        string prompt,
        CancellationToken cancellationToken);
}