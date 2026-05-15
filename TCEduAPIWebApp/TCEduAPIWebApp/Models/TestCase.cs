using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using TCEduAPIWebApp.Models.Enums;

namespace TCEduAPIWebApp.Models
{
    public class TestCase : Entity
    {
        [Required(ErrorMessage = "Test Case title is a required field")]
        [StringLength(250)]
        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        [Required(ErrorMessage = "Test Case steps are mandatory")]
        public string Steps { get; set; } = null!;

        [Required(ErrorMessage = "Expected result is a mandatory field")]
        [Display(Name = "Expected result")]
        public string ExpectedResult { get; set; } = null!;
        public TestCasePriority Priority { get; set; }
        public TestCaseSeverity Severity { get; set; }
        public TestCaseStatus Status { get; set; } = TestCaseStatus.Draft;

        [Required]
        public int UserStoryId { get; set; }
        public UserStory UserStory { get; set; } = null!;
        public int? SubmissionId { get; set; }
        public Submission? Submission { get; set; }
    }
}
