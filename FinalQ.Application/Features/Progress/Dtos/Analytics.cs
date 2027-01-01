namespace FinalQ.Application.Progress;

public record Analytics(int Answered, int? Accuracy, int Slides, double WeekStudyHours, List<DayActivity> Week,
    List<TopicAccuracy> Topics);
