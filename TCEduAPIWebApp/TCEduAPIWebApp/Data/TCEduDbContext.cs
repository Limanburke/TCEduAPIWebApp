using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TCEduAPIWebApp.Models;

namespace TCEduAPIWebApp.Data
{
    public class TCEduDbContext : IdentityDbContext<User, IdentityRole<int>, int>
    {
        public TCEduDbContext(DbContextOptions<TCEduDbContext> options)
            : base(options)
        {}

        public DbSet<Project> Projects { get; set; }
        public DbSet<UserProject> UserProjects { get; set; }
        public DbSet<ProjectRequest> ProjectRequests { get; set; }
        public DbSet<UserStory> UserStories { get; set; }
        public DbSet<TestCase> TestCases { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<CheckList> CheckLists { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<UserProject>()
                .HasKey(up => new { up.UserId, up.ProjectId });

            builder.Entity<ProjectRequest>()
                .HasIndex(pr => new { pr.UserId, pr.ProjectId })
                .IsUnique();

            builder.Entity<TestCase>()
                .HasOne(tc => tc.Submission)
                .WithMany(s => s.TestCases)
                .HasForeignKey(tc => tc.SubmissionId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Submission>()
                .HasOne(s => s.Author)
                .WithMany()
                .HasForeignKey(s => s.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Submission>()
                .HasOne(s => s.Reviewer)
                .WithMany()
                .HasForeignKey(s => s.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}