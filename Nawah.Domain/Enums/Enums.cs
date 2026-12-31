namespace Nawah.Domain.Enums;

public enum Discipline { General, Medical, Engineering, Computing, Business, Law, Science, Humanities }

public enum Difficulty { Easy, Medium, Hard, Mixed }

public enum ThemeMode { System, Light, Dark }

public enum MaterialStatus { Uploaded, Processing, Ready, Failed }

public enum JobType { Extract, Questions, Exam, Flashcards, Document }

public enum JobStatus { Pending, Running, Completed, Failed }

public enum QuestionType { MultipleChoice, TrueFalse, FillBlank, ShortAnswer, Essay }

public enum ExamStatus { Preparing, Ready, InProgress, Submitted, Failed }

public enum DocumentKind { Summary, DetailedSummary, MindMap, Tables, StudyGuide }

public enum PlanTaskKind { Study, Review, Exam, Assignment }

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
