using Learn_IoT.Models;
using Microsoft.EntityFrameworkCore;

namespace Learn_IoT.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<LessonProgress> LessonProgressEntries => Set<LessonProgress>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<SubmissionReview> SubmissionReviews => Set<SubmissionReview>();
    public DbSet<LessonQuestion> LessonQuestions => Set<LessonQuestion>();
    public DbSet<QuestionReply> QuestionReplies => Set<QuestionReply>();
    public DbSet<CampSession> CampSessions => Set<CampSession>();
    public DbSet<CampParticipant> CampParticipants => Set<CampParticipant>();
    public DbSet<ActivityRound> ActivityRounds => Set<ActivityRound>();
    public DbSet<RoundCompletion> RoundCompletions => Set<RoundCompletion>();
    public DbSet<SeatAssignment> SeatAssignments => Set<SeatAssignment>();
    internal DbSet<HelpRequest> HelpRequests => Set<HelpRequest>();
    internal DbSet<StudentFollowUp> StudentFollowUps => Set<StudentFollowUp>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Preserve legacy course links stored before videos moved to lessons.
        model.Entity<Course>().Property<string>("YoutubeUrl").IsRequired(false);
        model.Entity<UserAccount>().Property(x => x.Email).HasMaxLength(254);
        model.Entity<UserAccount>().HasIndex(x => x.Email).IsUnique();
        model.Entity<UserAccount>().Property(x => x.Role).IsConcurrencyToken();
        model.Entity<Enrollment>().HasKey(x => new { x.CourseId, x.StudentId });
        model.Entity<LessonProgress>().HasKey(x => new { x.StudentId, x.LessonId });
        model.Entity<CampParticipant>().HasKey(x => new { x.SessionId, x.StudentId });
        model.Entity<SeatAssignment>().HasKey(x => new { x.SessionId, x.StudentId });
        model.Entity<RoundCompletion>().HasKey(x => new { x.RoundId, x.StudentId });
        model.Entity<SubmissionReview>().HasKey(x => x.SubmissionId);

        model.Entity<Lesson>().HasOne<Course>().WithMany(x => x.Lessons)
            .HasForeignKey(x => x.CourseId);
        model.Entity<Enrollment>().HasOne<Course>().WithMany(x => x.Enrollments)
            .HasForeignKey(x => x.CourseId);
        model.Entity<Exercise>().HasOne<Lesson>().WithMany(x => x.Exercises)
            .HasForeignKey(x => x.LessonId);
        model.Entity<LessonProgress>().HasOne<Lesson>().WithMany(x => x.ProgressEntries)
            .HasForeignKey(x => x.LessonId);
        model.Entity<LessonQuestion>().HasOne<Lesson>().WithMany(x => x.Questions)
            .HasForeignKey(x => x.LessonId);
        model.Entity<Submission>().HasOne<Exercise>().WithMany(x => x.Submissions)
            .HasForeignKey(x => x.ExerciseId);
        model.Entity<QuestionReply>().HasOne<LessonQuestion>().WithMany(x => x.Replies)
            .HasForeignKey(x => x.QuestionId);
        model.Entity<Enrollment>().HasOne<UserAccount>().WithMany(x => x.Enrollments)
            .HasForeignKey(x => x.StudentId);
        model.Entity<LessonProgress>().HasOne<UserAccount>().WithMany(x => x.LessonProgressEntries)
            .HasForeignKey(x => x.StudentId);
        model.Entity<Submission>().HasOne<UserAccount>().WithMany(x => x.Submissions)
            .HasForeignKey(x => x.StudentId);
        model.Entity<LessonQuestion>().HasOne<UserAccount>().WithMany(x => x.Questions)
            .HasForeignKey(x => x.StudentId);
        model.Entity<CampParticipant>().HasOne<UserAccount>().WithMany(x => x.CampParticipations)
            .HasForeignKey(x => x.StudentId);
        model.Entity<SubmissionReview>().HasOne<UserAccount>().WithMany()
            .HasForeignKey(x => x.ReviewerId);
        model.Entity<QuestionReply>().HasOne<UserAccount>().WithMany()
            .HasForeignKey(x => x.AuthorId);
        model.Entity<CampSession>().HasOne<UserAccount>().WithMany()
            .HasForeignKey(x => x.InstructorId);
        model.Entity<CampParticipant>().HasOne<CampSession>().WithMany(x => x.Participants)
            .HasForeignKey(x => x.SessionId);
        model.Entity<SeatAssignment>().HasOne<CampSession>().WithMany(x => x.SeatAssignments)
            .HasForeignKey(x => x.SessionId);
        model.Entity<ActivityRound>().HasOne<CampSession>().WithMany(x => x.Rounds)
            .HasForeignKey(x => x.SessionId);
        model.Entity<RoundCompletion>().HasOne<ActivityRound>().WithMany(x => x.Completions)
            .HasForeignKey(x => x.RoundId);
        model.Entity<RoundCompletion>().HasOne<UserAccount>().WithMany()
            .HasForeignKey(x => x.StudentId);
        model.Entity<HelpRequest>().HasOne<CampParticipant>().WithMany(x => x.HelpRequests)
            .HasForeignKey(x => new { x.SessionId, x.StudentId });
        model.Entity<StudentFollowUp>().HasOne<CampParticipant>().WithMany(x => x.FollowUps)
            .HasForeignKey(x => new { x.SessionId, x.StudentId });
        model.Entity<HelpRequest>().HasOne<UserAccount>().WithMany()
            .HasForeignKey(x => x.AssignedTaId);
        model.Entity<HelpRequest>().HasOne<UserAccount>().WithMany()
            .HasForeignKey(x => x.ReportedById);
        model.Entity<StudentFollowUp>().HasOne<UserAccount>().WithMany()
            .HasForeignKey(x => x.RecordedById);

        model.Entity<SubmissionReview>().HasOne<Submission>().WithOne()
            .HasForeignKey<SubmissionReview>(x => x.SubmissionId);
        model.Entity<SeatAssignment>().HasOne<CampParticipant>().WithOne()
            .HasForeignKey<SeatAssignment>(x => new { x.SessionId, x.StudentId });

        model.Entity<Lesson>().HasQueryFilter(l => !l.IsDeleted);
        model.Entity<Exercise>().HasQueryFilter(e => !e.IsDeleted);
        model.Entity<Lesson>().HasIndex(x => new { x.CourseId, x.Position })
            .IsUnique().HasFilter("[IsDeleted] = 0");
        model.Entity<Exercise>().HasIndex(x => new { x.LessonId, x.Position })
            .IsUnique().HasFilter("[IsDeleted] = 0");
        model.Entity<Submission>().HasIndex(s => new { s.StudentId, s.ExerciseId, s.AttemptNumber }).IsUnique();
        model.Entity<ActivityRound>().HasIndex(x => new { x.SessionId, x.RoundNumber }).IsUnique();
        model.Entity<ActivityRound>().HasIndex(x => x.SessionId).IsUnique().HasFilter("[EndedAt] IS NULL");
        model.Entity<StudentFollowUp>().HasIndex(x => new { x.SessionId, x.StudentId })
            .IsUnique().HasFilter("[ResolvedAt] IS NULL");
        model.Entity<HelpRequest>().HasIndex(x => new { x.SessionId, x.StudentId })
            .IsUnique().HasFilter("[ClosedAt] IS NULL");
        model.Entity<SeatAssignment>().HasIndex(x => new { x.SessionId, x.DeskNumber, x.SeatNumber }).IsUnique();
        model.Entity<SeatAssignment>().ToTable(t => t.HasCheckConstraint("CK_SeatAssignment_Position",
            "[DeskNumber] >= 1 AND [SeatNumber] BETWEEN 1 AND 2"));
        model.Entity<CampSession>().HasIndex(s => s.SessionDate);
        model.Entity<CampSession>().HasIndex(s => s.Status).IsUnique().HasFilter("[Status] = 1");
        model.Entity<CampSession>().ToTable(t => t.HasCheckConstraint("CK_CampSession_DeskCount", "[DeskCount] > 0"));

        foreach (var entity in model.Model.GetEntityTypes())
        {
            foreach (var relationship in entity.GetForeignKeys())
                relationship.DeleteBehavior = DeleteBehavior.NoAction;
        }
    }
}
