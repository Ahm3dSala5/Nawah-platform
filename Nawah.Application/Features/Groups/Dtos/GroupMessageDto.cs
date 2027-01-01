namespace Nawah.Application.Groups;

public record GroupMessageDto(Guid Id, string Author, string Text, DateTime CreatedAt, bool Mine);
