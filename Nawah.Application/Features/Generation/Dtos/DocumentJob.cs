using Nawah.Domain.Entities;
using Nawah.Domain.Enums;
using System.Text.Json;
using System.Text;

namespace Nawah.Application.Generation;

public record DocumentJob(DocumentKind Kind, string Language);
