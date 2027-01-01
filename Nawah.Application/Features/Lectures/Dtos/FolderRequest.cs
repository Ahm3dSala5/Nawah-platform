using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Lectures;

public record FolderRequest(string Name, Guid? ParentId);
