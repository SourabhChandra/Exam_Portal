using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ExamSystem.Data;
using ExamSystem.Models;
using System.Security.Claims;
using System.Text.Json;
using Azure;
using Azure.AI.OpenAI;
using OpenAI.Chat;

namespace ExamSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExamController : ControllerBase
{
    private readonly ExamDbContext _context;
    private readonly IConfiguration _configuration;

    public ExamController(ExamDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> GetExams()
    {
        var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

        if (userRole == "Instructor")
        {
            var instructorExams = await _context.Exams
                .Include(e => e.Questions)
                .Include(e => e.Attempts)
                .ThenInclude(a => a.Student)
                .Where(e => e.InstructorId == userId)
                .ToListAsync();
            return Ok(instructorExams);
        }
        else
        {
            var studentExams = await _context.Exams
                .Include(e => e.Questions)
                .Include(e => e.Attempts.Where(a => a.StudentId == userId))
                .Where(e => e.IsActive)
                .ToListAsync();
            return Ok(studentExams);
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetExam(int id)
    {
        var exam = await _context.Exams
            .Include(e => e.Questions)
            .Include(e => e.Attempts)
            .ThenInclude(a => a.Student)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (exam == null) return NotFound();
        return Ok(exam);
    }

    [HttpPost]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> CreateExam(CreateExamRequest request)
    {
        var instructorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

        var exam = new Exam
        {
            Title = request.Title,
            Description = request.Description,
            Duration = request.Duration,
            RequiresProctoring = request.RequiresProctoring,
            InstructorId = instructorId
        };

        if (request.Questions != null)
        {
            exam.Questions = request.Questions.Select(q => new Question
            {
                Text = q.Text,
                Type = q.Type,
                Options = q.Options,
                CorrectAnswer = q.CorrectAnswer,
                Points = q.Points
            }).ToList();
        }

        _context.Exams.Add(exam);
        await _context.SaveChangesAsync();

        return Ok(exam);
    }



    [HttpPost("generate-ai")]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> GenerateExamWithAI(GenerateExamRequest request)
    {
        try
        {
            var endpoint = _configuration["AzureOpenAI:Endpoint"];
            var apiKey = _configuration["AzureOpenAI:ApiKey"];
            var deploymentName = _configuration["AzureOpenAI:DeploymentName"];

            if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(deploymentName))
            {
                throw new Exception("Azure OpenAI configuration incomplete");
            }

            var azureClient = new AzureOpenAIClient(new Uri(endpoint), new AzureKeyCredential(apiKey));
            var chatClient = azureClient.GetChatClient(deploymentName);

            var prompt = $@"Generate {request.QuestionCount} {request.Difficulty} level {request.QuestionType} questions about {request.Topic}.

Return ONLY a valid JSON array in this exact format:
[
  {{
    ""text"": ""Question about {request.Topic}?"",
    ""type"": ""{request.QuestionType}"",
    ""options"": [""Option 1"", ""Option 2"", ""Option 3"", ""Option 4""],
    ""correctAnswer"": ""Option 1"",
    ""points"": 10
  }}
]";

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are an expert educator. Generate high-quality exam questions. Return only valid JSON array."),
                new UserChatMessage(prompt)
            };

            var response = await chatClient.CompleteChatAsync(messages);
            var aiContent = response.Value.Content[0].Text;
            
            var questions = JsonSerializer.Deserialize<List<object>>(aiContent);
            return Ok(new { questions });
        }
        catch (Exception ex)
        {
            var questions = new List<object>();
            var points = request.Difficulty == "Beginner" ? 5 : request.Difficulty == "Intermediate" ? 10 : 15;
            
            for (int i = 0; i < request.QuestionCount; i++)
            {
                if (request.QuestionType == "MultipleChoice" || request.QuestionType == "Mixed")
                {
                    questions.Add(new {
                        text = $"Which concept is most important in {request.Topic}?",
                        type = "MultipleChoice",
                        options = new[] { $"Core principles of {request.Topic}", $"Advanced {request.Topic} techniques", $"Practical {request.Topic} applications", $"Theoretical {request.Topic} frameworks" },
                        correctAnswer = $"Core principles of {request.Topic}",
                        points = points
                    });
                }
                else if (request.QuestionType == "TrueFalse")
                {
                    questions.Add(new {
                        text = $"{request.Topic} requires understanding of fundamental concepts.",
                        type = "TrueFalse",
                        options = new[] { "True", "False" },
                        correctAnswer = "True",
                        points = points
                    });
                }
            }
            
            return Ok(new { questions });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> UpdateExam(int id, CreateExamRequest request)
    {
        var exam = await _context.Exams.Include(e => e.Questions).FirstOrDefaultAsync(e => e.Id == id);
        if (exam == null) return NotFound();

        var instructorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        if (exam.InstructorId != instructorId) return Forbid();

        exam.Title = request.Title;
        exam.Description = request.Description;
        exam.Duration = request.Duration;
        exam.RequiresProctoring = request.RequiresProctoring;

        // Delete related answers first to avoid foreign key constraint
        var questionIds = exam.Questions.Select(q => q.Id).ToList();
        var answers = await _context.Answers.Where(a => questionIds.Contains(a.QuestionId)).ToListAsync();
        _context.Answers.RemoveRange(answers);

        // Update questions
        _context.Questions.RemoveRange(exam.Questions);
        if (request.Questions != null)
        {
            exam.Questions = request.Questions.Select(q => new Question
            {
                Text = q.Text,
                Type = q.Type,
                Options = q.Options,
                CorrectAnswer = q.CorrectAnswer,
                Points = q.Points,
                ExamId = exam.Id
            }).ToList();
        }

        await _context.SaveChangesAsync();
        return Ok(exam);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> DeleteExam(int id)
    {
        var exam = await _context.Exams.FindAsync(id);
        if (exam == null) return NotFound();

        var instructorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        if (exam.InstructorId != instructorId) return Forbid();

        _context.Exams.Remove(exam);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id}/attempt")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> SubmitExamAttempt(int id, SubmitExamRequest request)
    {
        var studentId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        var exam = await _context.Exams.Include(e => e.Questions).FirstOrDefaultAsync(e => e.Id == id);
        
        if (exam == null) return NotFound();

        // Calculate score
        var totalPoints = exam.Questions.Sum(q => q.Points);
        var score = 0;
        var answers = new List<Answer>();

        foreach (var question in exam.Questions)
        {
            var userAnswer = request.Answers.GetValueOrDefault(question.Id.ToString(), "");
            var isCorrect = false;
            var pointsEarned = 0;

            if (question.Type == QuestionType.MultipleChoice || question.Type == QuestionType.TrueFalse)
            {
                isCorrect = userAnswer == question.CorrectAnswer;
                pointsEarned = isCorrect ? question.Points : 0;
            }
            else if (question.Type == QuestionType.ShortAnswer && !string.IsNullOrWhiteSpace(userAnswer))
            {
                pointsEarned = (int)(question.Points * 0.8); // Partial credit
            }

            score += pointsEarned;
            answers.Add(new Answer
            {
                QuestionId = question.Id,
                UserAnswer = userAnswer,
                IsCorrect = isCorrect,
                PointsEarned = pointsEarned
            });
        }

        var attempt = new ExamAttempt
        {
            ExamId = id,
            StudentId = studentId,
            Score = score,
            TotalPoints = totalPoints,
            Percentage = Math.Round((double)score / totalPoints * 100, 2),
            Answers = answers
        };

        _context.ExamAttempts.Add(attempt);
        await _context.SaveChangesAsync();

        return Ok(new { score, totalPoints, percentage = attempt.Percentage });
    }

    [HttpPost("{attemptId}/proctoring-event")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> LogProctoringEvent(int attemptId, ProctoringEventRequest request)
    {
        var proctoringEvent = new ProctoringEvent
        {
            AttemptId = attemptId,
            EventType = request.EventType,
            Description = request.Description
        };

        _context.ProctoringEvents.Add(proctoringEvent);
        await _context.SaveChangesAsync();

        return Ok();
    }
}

public record CreateExamRequest(string Title, string Description, int Duration, bool RequiresProctoring, List<CreateQuestionRequest>? Questions);
public record CreateQuestionRequest(string Text, QuestionType Type, List<string> Options, string CorrectAnswer, int Points);
public record GenerateExamRequest(string Topic, string Difficulty, string QuestionType, int QuestionCount);
public record SubmitExamRequest(Dictionary<string, string> Answers);
public record ProctoringEventRequest(string EventType, string Description);