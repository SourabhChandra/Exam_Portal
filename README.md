# 📝 ExamSystem API

> A powerful RESTful API for managing online exams — built with **ASP.NET Core 9** and **SQL Server**.
> Supports role-based access, AI-powered question generation via **Azure OpenAI**, and real-time exam proctoring.

---

## 📋 Table of Contents

- [Tech Stack](#-tech-stack)
- [Project Structure](#-project-structure)
- [Getting Started](#-getting-started)
- [Configuration](#-configuration)
- [API Endpoints](#-api-endpoints)
- [Data Models](#-data-models)
- [Scoring Logic](#-scoring-logic)
- [CORS](#-cors)

---

## 🛠️ Tech Stack

| Category | Technology |
|---|---|
| 🌐 Framework | ASP.NET Core 9 (Web API) |
| 🗄️ Database | SQL Server + Entity Framework Core 9 |
| 🔐 Authentication | JWT Bearer Tokens |
| 🔑 Password Hashing | BCrypt.Net-Next |
| 🤖 AI Integration | Azure OpenAI (GPT) |
| 📖 API Docs | Swagger / OpenAPI |

---

## 📁 Project Structure

```
ExamSystem/
├── 🎮 Controllers/
│   ├── AuthController.cs       # Register & login
│   └── ExamController.cs       # Exam CRUD, AI generation, attempts, proctoring
├── 🗃️ Data/
│   └── ExamDbContext.cs        # EF Core DbContext
├── 📦 Models/
│   ├── User.cs                 # User, UserRole
│   └── Exam.cs                 # Exam, Question, ExamAttempt, Answer, ProctoringEvent
├── 🔄 Migrations/              # EF Core migrations
├── ⚙️ Program.cs               # App configuration & middleware
└── 🔧 appsettings.json         # Connection strings, JWT, Azure OpenAI config
```

---

## 🚀 Getting Started

### ✅ Prerequisites

| Requirement | Details |
|---|---|
| 🟣 .NET 9 SDK | [Download here](https://dotnet.microsoft.com/download) |
| 🗄️ SQL Server | Any local or remote SQL Server instance |
| 🤖 Azure OpenAI | *(Optional)* Required only for AI question generation |

### ▶️ Run

```bash
# Apply database migrations
dotnet ef database update

# Start the API
dotnet run
```

> 💡 Swagger UI is available at `https://localhost:<port>/swagger` in development mode.

---

## ⚙️ Configuration

Update `appsettings.json` with your environment values:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=<your-server>;Database=ExamSystemDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Jwt": {
    "Key": "<your-secret-key-at-least-32-chars>",
    "Issuer": "ExamSystem",
    "Audience": "ExamSystemUsers"
  },
  "AzureOpenAI": {
    "ApiKey": "<your-azure-openai-api-key>",
    "Endpoint": "<your-azure-openai-endpoint>",
    "DeploymentName": "<your-deployment-name>"
  }
}
```

> ⚠️ **Security Warning:** Never commit real secrets to source control. Use [.NET User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets) locally and **Azure Key Vault** in production.

---

## 📡 API Endpoints

### 🔐 Auth — `/api/auth`

| Method | Endpoint | Description | Auth Required |
|---|---|---|---|
| `POST` | `/api/auth/register` | Register a new user | ❌ No |
| `POST` | `/api/auth/login` | Login and receive JWT | ❌ No |

<details>
<summary>📨 Register Request</summary>

```json
{
  "username": "john",
  "email": "john@example.com",
  "password": "secret",
  "role": "Student"
}
```
> Role can be `"Student"` or `"Instructor"`
</details>

<details>
<summary>📩 Login Response</summary>

```json
{
  "token": "<jwt>",
  "user": {
    "id": 1,
    "username": "john",
    "email": "john@example.com",
    "role": "Student"
  }
}
```
</details>

---

### 📚 Exams — `/api/exam`

> 🔒 All endpoints require `Authorization: Bearer <token>`

| Method | Endpoint | Role | Description |
|---|---|---|---|
| `GET` | `/api/exam` | 👥 Any | List exams (role-filtered) |
| `GET` | `/api/exam/{id}` | 👥 Any | Get exam by ID |
| `POST` | `/api/exam` | 🧑‍🏫 Instructor | Create exam with questions |
| `PUT` | `/api/exam/{id}` | 🧑‍🏫 Instructor | Update exam and questions |
| `DELETE` | `/api/exam/{id}` | 🧑‍🏫 Instructor | Delete exam |
| `POST` | `/api/exam/generate-ai` | 🧑‍🏫 Instructor | Generate questions via Azure OpenAI |
| `POST` | `/api/exam/{id}/attempt` | 🎓 Student | Submit exam answers |
| `POST` | `/api/exam/{attemptId}/proctoring-event` | 🎓 Student | Log a proctoring event |

<details>
<summary>📨 Create Exam Request</summary>

```json
{
  "title": "Math Quiz",
  "description": "Basic algebra",
  "duration": 60,
  "requiresProctoring": true,
  "questions": [
    {
      "text": "What is 2 + 2?",
      "type": "MultipleChoice",
      "options": ["3", "4", "5", "6"],
      "correctAnswer": "4",
      "points": 10
    }
  ]
}
```
</details>

<details>
<summary>🤖 AI Generation Request</summary>

```json
{
  "topic": "Python Programming",
  "difficulty": "Intermediate",
  "questionType": "MultipleChoice",
  "questionCount": 5
}
```

| Field | Options |
|---|---|
| `difficulty` | `Beginner`, `Intermediate`, `Advanced` |
| `questionType` | `MultipleChoice`, `TrueFalse`, `Mixed` |
</details>

<details>
<summary>📨 Submit Attempt Request</summary>

```json
{
  "answers": {
    "1": "4",
    "2": "True"
  }
}
```
> Keys are question IDs, values are the student's answers.
</details>

---

## 🗂️ Data Models

### 👤 User

| Field | Type | Description |
|---|---|---|
| `Id` | `int` | Primary key |
| `Username` | `string` | Display name |
| `Email` | `string` | Unique email (used for login) |
| `PasswordHash` | `string` | BCrypt hashed password |
| `Role` | `enum` | `Student` or `Instructor` |
| `CreatedAt` | `DateTime` | Account creation timestamp |

### 📄 Exam

| Field | Type | Description |
|---|---|---|
| `Id` | `int` | Primary key |
| `Title` | `string` | Exam title |
| `Description` | `string` | Exam description |
| `Duration` | `int` | Duration in minutes |
| `RequiresProctoring` | `bool` | Whether proctoring is enabled |
| `IsActive` | `bool` | Visibility to students |
| `InstructorId` | `int` | FK → User (Instructor) |
| `CreatedAt` | `DateTime` | Creation timestamp |

### ❓ Question

| Field | Type | Description |
|---|---|---|
| `Id` | `int` | Primary key |
| `Text` | `string` | Question text |
| `Type` | `enum` | `MultipleChoice`, `TrueFalse`, `ShortAnswer` |
| `Options` | `List<string>` | Answer choices (stored as JSON) |
| `CorrectAnswer` | `string` | Expected correct answer |
| `Points` | `int` | Points awarded for correct answer |

### 📊 ExamAttempt

| Field | Type | Description |
|---|---|---|
| `Id` | `int` | Primary key |
| `ExamId` | `int` | FK → Exam |
| `StudentId` | `int` | FK → User (Student) |
| `Score` | `int` | Points earned |
| `TotalPoints` | `int` | Maximum possible points |
| `Percentage` | `double` | Score as a percentage |
| `AttemptedAt` | `DateTime` | Submission timestamp |

### ✅ Answer

| Field | Type | Description |
|---|---|---|
| `Id` | `int` | Primary key |
| `QuestionId` | `int` | FK → Question |
| `AttemptId` | `int` | FK → ExamAttempt |
| `UserAnswer` | `string` | Student's submitted answer |
| `IsCorrect` | `bool` | Whether the answer was correct |
| `PointsEarned` | `int` | Points awarded |

### 🎥 ProctoringEvent

| Field | Type | Description |
|---|---|---|
| `Id` | `int` | Primary key |
| `AttemptId` | `int` | FK → ExamAttempt |
| `EventType` | `string` | e.g. `NoFaceDetected`, `MultipleFaces`, `TabSwitch` |
| `Description` | `string` | Additional event details |
| `Timestamp` | `DateTime` | When the event occurred |

---

## 🧮 Scoring Logic

| Question Type | Scoring Rule |
|---|---|
| ✅ MultipleChoice | Full points if correct, `0` otherwise |
| ✅ TrueFalse | Full points if correct, `0` otherwise |
| 📝 ShortAnswer | **80% partial credit** if a non-empty answer is provided |

---

## 🌐 CORS

Configured to allow requests from the following origins:

| Origin | Purpose |
|---|---|
| `http://localhost:4200` | Angular development server |
| `https://localhost:59833` | Local HTTPS dev environment |

---

<div align="center">
  <sub>Built with ❤️ using ASP.NET Core 9</sub>
</div>
