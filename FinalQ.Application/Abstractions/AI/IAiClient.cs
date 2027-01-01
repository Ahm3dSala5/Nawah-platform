namespace FinalQ.Application.Abstractions;

public interface IAiClient
{
    Task<string> CompleteAsync(string system, IReadOnlyList<AiTurn> turns, AiImage? image = null,
        int maxTokens = 4096, CancellationToken ct = default);
}
