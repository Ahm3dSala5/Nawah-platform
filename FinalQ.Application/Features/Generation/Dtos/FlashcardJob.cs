using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;
using System.Text.Json;
using System.Text;

namespace FinalQ.Application.Generation;

public record FlashcardJob(int Count, string Language);
