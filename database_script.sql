USE master;
GO

-- 1. Tạo Database
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'SmartTutorDb')
BEGIN
    CREATE DATABASE SmartTutorDb;
END
GO

-- 2. Sử dụng Database vừa tạo
USE SmartTutorDb;
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [Categories] (
    [CategoryID] int NOT NULL IDENTITY,
    [CategoryName] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([CategoryID])
);
GO

CREATE TABLE [Users] (
    [UserID] int NOT NULL IDENTITY,
    [Email] nvarchar(255) NOT NULL,
    [PasswordHash] nvarchar(255) NOT NULL,
    [FullName] nvarchar(100) NOT NULL,
    [Phone] nvarchar(20) NULL,
    [Avatar] nvarchar(500) NULL,
    [Bio] nvarchar(500) NULL,
    [Role] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([UserID])
);
GO

CREATE TABLE [Courses] (
    [CourseID] int NOT NULL IDENTITY,
    [CategoryID] int NULL,
    [CourseName] nvarchar(255) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [Thumbnail] nvarchar(500) NULL,
    [Price] decimal(18,2) NOT NULL,
    [IsActive] bit NOT NULL,
    [Category] nvarchar(100) NULL,
    [Tags] nvarchar(500) NULL,
    CONSTRAINT [PK_Courses] PRIMARY KEY ([CourseID]),
    CONSTRAINT [FK_Courses_Categories_CategoryID] FOREIGN KEY ([CategoryID]) REFERENCES [Categories] ([CategoryID])
);
GO

CREATE TABLE [Instructors] (
    [InstructorID] int NOT NULL IDENTITY,
    [UserID] int NOT NULL,
    [Expertise] nvarchar(255) NULL,
    [Degree] nvarchar(100) NULL,
    CONSTRAINT [PK_Instructors] PRIMARY KEY ([InstructorID]),
    CONSTRAINT [FK_Instructors_Users_UserID] FOREIGN KEY ([UserID]) REFERENCES [Users] ([UserID]) ON DELETE CASCADE
);
GO

CREATE TABLE [Notifications] (
    [NotificationID] int NOT NULL IDENTITY,
    [UserID] int NOT NULL,
    [Title] nvarchar(255) NOT NULL,
    [Message] nvarchar(1000) NOT NULL,
    [Type] int NOT NULL,
    [IsRead] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationID]),
    CONSTRAINT [FK_Notifications_Users_UserID] FOREIGN KEY ([UserID]) REFERENCES [Users] ([UserID]) ON DELETE CASCADE
);
GO

CREATE TABLE [ChatHistories] (
    [ChatID] int NOT NULL IDENTITY,
    [UserID] int NULL,
    [CourseID] int NULL,
    [Question] nvarchar(2000) NOT NULL,
    [Answer] nvarchar(4000) NULL,
    [ChatMode] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ChatHistories] PRIMARY KEY ([ChatID]),
    CONSTRAINT [FK_ChatHistories_Courses_CourseID] FOREIGN KEY ([CourseID]) REFERENCES [Courses] ([CourseID]),
    CONSTRAINT [FK_ChatHistories_Users_UserID] FOREIGN KEY ([UserID]) REFERENCES [Users] ([UserID])
);
GO

CREATE TABLE [CourseDiscounts] (
    [DiscountID] int NOT NULL IDENTITY,
    [CourseID] int NOT NULL,
    [DiscountPercent] decimal(5,2) NOT NULL,
    [StartDate] datetime2 NOT NULL,
    [EndDate] datetime2 NOT NULL,
    [Description] nvarchar(255) NULL,
    CONSTRAINT [PK_CourseDiscounts] PRIMARY KEY ([DiscountID]),
    CONSTRAINT [FK_CourseDiscounts_Courses_CourseID] FOREIGN KEY ([CourseID]) REFERENCES [Courses] ([CourseID]) ON DELETE CASCADE
);
GO

CREATE TABLE [CourseReviews] (
    [ReviewID] int NOT NULL IDENTITY,
    [StudentID] int NOT NULL,
    [CourseID] int NOT NULL,
    [Rating] tinyint NOT NULL,
    [Comment] nvarchar(1000) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_CourseReviews] PRIMARY KEY ([ReviewID]),
    CONSTRAINT [FK_CourseReviews_Courses_CourseID] FOREIGN KEY ([CourseID]) REFERENCES [Courses] ([CourseID]) ON DELETE CASCADE,
    CONSTRAINT [FK_CourseReviews_Users_StudentID] FOREIGN KEY ([StudentID]) REFERENCES [Users] ([UserID]) ON DELETE CASCADE
);
GO

CREATE TABLE [Lessons] (
    [LessonID] int NOT NULL IDENTITY,
    [CourseID] int NOT NULL,
    [Title] nvarchar(255) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [OrderNumber] int NOT NULL,
    [MeetingLink] nvarchar(500) NULL,
    [RecordLink] nvarchar(500) NULL,
    [LessonDate] datetime2 NULL,
    CONSTRAINT [PK_Lessons] PRIMARY KEY ([LessonID]),
    CONSTRAINT [FK_Lessons_Courses_CourseID] FOREIGN KEY ([CourseID]) REFERENCES [Courses] ([CourseID]) ON DELETE CASCADE
);
GO

CREATE TABLE [Orders] (
    [OrderID] int NOT NULL IDENTITY,
    [StudentID] int NOT NULL,
    [CourseID] int NOT NULL,
    [TotalPrice] decimal(18,2) NOT NULL,
    [PaidAmount] decimal(18,2) NOT NULL,
    [PaymentStatus] int NOT NULL,
    [OrderDate] datetime2 NOT NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([OrderID]),
    CONSTRAINT [FK_Orders_Courses_CourseID] FOREIGN KEY ([CourseID]) REFERENCES [Courses] ([CourseID]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Orders_Users_StudentID] FOREIGN KEY ([StudentID]) REFERENCES [Users] ([UserID]) ON DELETE NO ACTION
);
GO

CREATE TABLE [CourseAssignments] (
    [AssignmentID] int NOT NULL IDENTITY,
    [CourseID] int NOT NULL,
    [InstructorID] int NOT NULL,
    [CommissionRate] decimal(5,2) NOT NULL,
    [Status] int NOT NULL,
    [DeclineReason] nvarchar(500) NULL,
    [AssignedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_CourseAssignments] PRIMARY KEY ([AssignmentID]),
    CONSTRAINT [FK_CourseAssignments_Courses_CourseID] FOREIGN KEY ([CourseID]) REFERENCES [Courses] ([CourseID]) ON DELETE CASCADE,
    CONSTRAINT [FK_CourseAssignments_Instructors_InstructorID] FOREIGN KEY ([InstructorID]) REFERENCES [Instructors] ([InstructorID]) ON DELETE CASCADE
);
GO

CREATE TABLE [Materials] (
    [MaterialID] int NOT NULL IDENTITY,
    [LessonID] int NOT NULL,
    [Title] nvarchar(255) NULL,
    [FilePath] nvarchar(500) NOT NULL,
    [Type] int NOT NULL,
    CONSTRAINT [PK_Materials] PRIMARY KEY ([MaterialID]),
    CONSTRAINT [FK_Materials_Lessons_LessonID] FOREIGN KEY ([LessonID]) REFERENCES [Lessons] ([LessonID]) ON DELETE CASCADE
);
GO

CREATE TABLE [StudentAssignments] (
    [AssignmentID] int NOT NULL IDENTITY,
    [LessonID] int NOT NULL,
    [Title] nvarchar(255) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [Type] int NOT NULL,
    [Deadline] datetime2 NULL,
    CONSTRAINT [PK_StudentAssignments] PRIMARY KEY ([AssignmentID]),
    CONSTRAINT [FK_StudentAssignments_Lessons_LessonID] FOREIGN KEY ([LessonID]) REFERENCES [Lessons] ([LessonID]) ON DELETE CASCADE
);
GO

CREATE TABLE [StudentProgresses] (
    [ProgressID] int NOT NULL IDENTITY,
    [StudentID] int NOT NULL,
    [LessonID] int NOT NULL,
    [IsCompleted] bit NOT NULL,
    [LastAccessed] datetime2 NULL,
    CONSTRAINT [PK_StudentProgresses] PRIMARY KEY ([ProgressID]),
    CONSTRAINT [FK_StudentProgresses_Lessons_LessonID] FOREIGN KEY ([LessonID]) REFERENCES [Lessons] ([LessonID]) ON DELETE CASCADE,
    CONSTRAINT [FK_StudentProgresses_Users_StudentID] FOREIGN KEY ([StudentID]) REFERENCES [Users] ([UserID]) ON DELETE CASCADE
);
GO

CREATE TABLE [Enrollments] (
    [EnrollmentID] int NOT NULL IDENTITY,
    [StudentID] int NOT NULL,
    [CourseID] int NOT NULL,
    [OrderID] int NOT NULL,
    [Status] int NOT NULL,
    [SuspendedAt] datetime2 NULL,
    [ResumedAt] datetime2 NULL,
    [SuspendReason] nvarchar(500) NULL,
    [EnrolledAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Enrollments] PRIMARY KEY ([EnrollmentID]),
    CONSTRAINT [FK_Enrollments_Courses_CourseID] FOREIGN KEY ([CourseID]) REFERENCES [Courses] ([CourseID]) ON DELETE CASCADE,
    CONSTRAINT [FK_Enrollments_Orders_OrderID] FOREIGN KEY ([OrderID]) REFERENCES [Orders] ([OrderID]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Enrollments_Users_StudentID] FOREIGN KEY ([StudentID]) REFERENCES [Users] ([UserID]) ON DELETE CASCADE
);
GO

CREATE TABLE [Payments] (
    [PaymentID] int NOT NULL IDENTITY,
    [OrderID] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [PaymentMethod] nvarchar(50) NULL,
    [Note] nvarchar(500) NULL,
    [PaidAt] datetime2 NOT NULL,
    [CreatedBy] int NOT NULL,
    CONSTRAINT [PK_Payments] PRIMARY KEY ([PaymentID]),
    CONSTRAINT [FK_Payments_Orders_OrderID] FOREIGN KEY ([OrderID]) REFERENCES [Orders] ([OrderID]) ON DELETE CASCADE,
    CONSTRAINT [FK_Payments_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserID]) ON DELETE NO ACTION
);
GO

CREATE TABLE [QuizQuestions] (
    [QuestionID] int NOT NULL IDENTITY,
    [AssignmentID] int NOT NULL,
    [QuestionText] nvarchar(1000) NOT NULL,
    [OptionA] nvarchar(500) NOT NULL,
    [OptionB] nvarchar(500) NOT NULL,
    [OptionC] nvarchar(500) NOT NULL,
    [OptionD] nvarchar(500) NOT NULL,
    [CorrectOption] int NOT NULL,
    [OrderNumber] int NOT NULL,
    CONSTRAINT [PK_QuizQuestions] PRIMARY KEY ([QuestionID]),
    CONSTRAINT [FK_QuizQuestions_StudentAssignments_AssignmentID] FOREIGN KEY ([AssignmentID]) REFERENCES [StudentAssignments] ([AssignmentID]) ON DELETE CASCADE
);
GO

CREATE TABLE [Submissions] (
    [SubmissionID] int NOT NULL IDENTITY,
    [AssignmentID] int NOT NULL,
    [StudentID] int NOT NULL,
    [FilePath] nvarchar(500) NOT NULL,
    [SubmissionDate] datetime2 NOT NULL,
    [Grade] decimal(4,1) NULL,
    [Feedback] nvarchar(1000) NULL,
    CONSTRAINT [PK_Submissions] PRIMARY KEY ([SubmissionID]),
    CONSTRAINT [FK_Submissions_StudentAssignments_AssignmentID] FOREIGN KEY ([AssignmentID]) REFERENCES [StudentAssignments] ([AssignmentID]) ON DELETE CASCADE,
    CONSTRAINT [FK_Submissions_Users_StudentID] FOREIGN KEY ([StudentID]) REFERENCES [Users] ([UserID]) ON DELETE CASCADE
);
GO

CREATE TABLE [QuizAnswers] (
    [AnswerID] int NOT NULL IDENTITY,
    [QuestionID] int NOT NULL,
    [StudentID] int NOT NULL,
    [SelectedOption] int NOT NULL,
    [IsCorrect] bit NULL,
    [SubmittedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_QuizAnswers] PRIMARY KEY ([AnswerID]),
    CONSTRAINT [FK_QuizAnswers_QuizQuestions_QuestionID] FOREIGN KEY ([QuestionID]) REFERENCES [QuizQuestions] ([QuestionID]) ON DELETE CASCADE,
    CONSTRAINT [FK_QuizAnswers_Users_StudentID] FOREIGN KEY ([StudentID]) REFERENCES [Users] ([UserID]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_Categories_CategoryName] ON [Categories] ([CategoryName]);
GO

CREATE INDEX [IX_ChatHistories_CourseID] ON [ChatHistories] ([CourseID]);
GO

CREATE INDEX [IX_ChatHistories_UserID] ON [ChatHistories] ([UserID]);
GO

CREATE INDEX [IX_CourseAssignments_CourseID] ON [CourseAssignments] ([CourseID]);
GO

CREATE INDEX [IX_CourseAssignments_InstructorID] ON [CourseAssignments] ([InstructorID]);
GO

CREATE INDEX [IX_CourseDiscounts_CourseID] ON [CourseDiscounts] ([CourseID]);
GO

CREATE INDEX [IX_CourseReviews_CourseID] ON [CourseReviews] ([CourseID]);
GO

CREATE INDEX [IX_CourseReviews_StudentID] ON [CourseReviews] ([StudentID]);
GO

CREATE INDEX [IX_Courses_CategoryID] ON [Courses] ([CategoryID]);
GO

CREATE INDEX [IX_Enrollments_CourseID] ON [Enrollments] ([CourseID]);
GO

CREATE INDEX [IX_Enrollments_OrderID] ON [Enrollments] ([OrderID]);
GO

CREATE INDEX [IX_Enrollments_StudentID] ON [Enrollments] ([StudentID]);
GO

CREATE UNIQUE INDEX [IX_Instructors_UserID] ON [Instructors] ([UserID]);
GO

CREATE INDEX [IX_Lessons_CourseID] ON [Lessons] ([CourseID]);
GO

CREATE INDEX [IX_Materials_LessonID] ON [Materials] ([LessonID]);
GO

CREATE INDEX [IX_Notifications_UserID] ON [Notifications] ([UserID]);
GO

CREATE INDEX [IX_Orders_CourseID] ON [Orders] ([CourseID]);
GO

CREATE INDEX [IX_Orders_StudentID] ON [Orders] ([StudentID]);
GO

CREATE INDEX [IX_Payments_CreatedBy] ON [Payments] ([CreatedBy]);
GO

CREATE INDEX [IX_Payments_OrderID] ON [Payments] ([OrderID]);
GO

CREATE INDEX [IX_QuizAnswers_QuestionID] ON [QuizAnswers] ([QuestionID]);
GO

CREATE INDEX [IX_QuizAnswers_StudentID] ON [QuizAnswers] ([StudentID]);
GO

CREATE INDEX [IX_QuizQuestions_AssignmentID] ON [QuizQuestions] ([AssignmentID]);
GO

CREATE INDEX [IX_StudentAssignments_LessonID] ON [StudentAssignments] ([LessonID]);
GO

CREATE INDEX [IX_StudentProgresses_LessonID] ON [StudentProgresses] ([LessonID]);
GO

CREATE INDEX [IX_StudentProgresses_StudentID] ON [StudentProgresses] ([StudentID]);
GO

CREATE INDEX [IX_Submissions_AssignmentID] ON [Submissions] ([AssignmentID]);
GO

CREATE INDEX [IX_Submissions_StudentID] ON [Submissions] ([StudentID]);
GO

CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260314181613_InitialCreate_SqlServer', N'8.0.10');
GO

COMMIT;
GO

