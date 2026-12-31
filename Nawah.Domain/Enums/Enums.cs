namespace Nawah.Domain.Enums;

public enum Discipline { General, Medical, Engineering, Computing, Business, Law, Science, Humanities }

public enum Difficulty { Easy, Medium, Hard, Mixed }

public enum ThemeMode { System, Light, Dark }

public enum MaterialStatus { Uploaded, Processing, Ready, Failed }

public enum UserTokenPurpose { EmailVerification, PasswordReset }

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
