using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Study;

public record Dashboard(int Lectures, int QuestionsSolved, int? Accuracy, int StudyMinutes, int DueFlashcards,
    int StreakDays, List<TopicStat> WeakTopics, List<PlanTask> Today, Guid? ContinueLectureId);
