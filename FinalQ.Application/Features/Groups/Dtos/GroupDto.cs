namespace FinalQ.Application.Groups;

public record GroupDto(Guid Id, string Name, string InviteCode, int Members);
