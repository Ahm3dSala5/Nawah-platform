namespace FinalQ.Domain.Enums;

[Flags]
public enum StudyGoals
{
    None = 0,
    ImproveGrades = 1,
    ExamPrep = 2,
    UnderstandLectures = 4,
    DailyStudy = 8,
    ProfessionalExams = 16,
    NewSkills = 32,
    TimeManagement = 64,
    CatchUp = 128
}
