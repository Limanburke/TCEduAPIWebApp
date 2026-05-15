using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;
using TCEduAPIWebApp.Models.Enums;

namespace TCEduAPIWebApp.Models
{
    public class Submission : Entity
    {
        [Required]
        public int AuthorId { get; set; }

        public User Author { get; set; } = null!;

        public int? ReviewerId { get; set; }
        public User? Reviewer { get; set; }

        [Required]
        [Display(Name = "Status of submission")]
        public SubmissionStatus Status { get; set; }

        [Display(Name = "Mentor's feedback")]
        public string? Feedback { get; set; }

        [Range(1, 10)]
        [Display(Name = "Quality score")]
        public int? QualityScore { get; set; }

        [Required]
        [DisplayName("Date of submittion")]
        [DataType(DataType.DateTime)]
        public DateTime SubmittedAt { get; set; }

        [DisplayName("Date of review")]
        [DataType(DataType.DateTime)]
        public DateTime? ReviewedAt { get; set; }
        public ICollection<TestCase> TestCases { get; set; } = new List<TestCase>();
    }
}
