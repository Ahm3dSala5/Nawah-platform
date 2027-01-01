using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Study;

public record Dashboard(int Lectures, int QuestionsSolved, int? Accuracy, int StudyMinutes, int DueFlashcards,
    int StreakDays, List<TopicStat> WeakTopics, List<PlanTask> Today, Guid? ContinueLectureId);
