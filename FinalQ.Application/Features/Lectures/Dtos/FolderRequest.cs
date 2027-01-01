using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Lectures;

public record FolderRequest(string Name, Guid? ParentId);
