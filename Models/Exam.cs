namespace ExamSystem.Models;

public class Exam
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Duration { get; set; } // in minutes
    public bool RequiresProctoring { get; set; }
    public bool IsActive { get; set; } = true;
    public int InstructorId { get; set; }
    public User Instructor { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Question> Questions { get; set; } = new();
    public List<ExamAttempt> Attempts { get; set; } = new();
}

public class Question
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public QuestionType Type { get; set; }
    public List<string> Options { get; set; } = new();
    public string CorrectAnswer { get; set; } = string.Empty;
    public int Points { get; set; }
    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;
}

public class ExamAttempt
{
    public int Id { get; set; }
    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;
    public int StudentId { get; set; }
    public User Student { get; set; } = null!;
    public int Score { get; set; }
    public int TotalPoints { get; set; }
    public double Percentage { get; set; }
    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
    public List<Answer> Answers { get; set; } = new();
    public List<ProctoringEvent> ProctoringEvents { get; set; } = new();
}

public class Answer
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public int AttemptId { get; set; }
    public ExamAttempt Attempt { get; set; } = null!;
    public string UserAnswer { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int PointsEarned { get; set; }
}

public class ProctoringEvent
{
    public int Id { get; set; }
    public int AttemptId { get; set; }
    public ExamAttempt Attempt { get; set; } = null!;
    public string EventType { get; set; } = string.Empty; // "NoFaceDetected", "MultipleFaces", "TabSwitch"
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public enum QuestionType
{
    MultipleChoice,
    TrueFalse,
    ShortAnswer
}