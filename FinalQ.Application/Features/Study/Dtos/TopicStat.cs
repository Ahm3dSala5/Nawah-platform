using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Study;

public record TopicStat(string Topic, int Attempts, int Accuracy);
