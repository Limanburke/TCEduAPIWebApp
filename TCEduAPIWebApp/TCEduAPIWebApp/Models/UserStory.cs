using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text;

namespace TCEduAPIWebApp.Models
{
    public class UserStory : Entity
    {
        [Required(ErrorMessage = "Title of User Story is required")]
        [StringLength(200)]
        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        [Required]
        public int ProjectId { get; set; }

        [JsonIgnore]
        public Project? Project { get; set; }

        [JsonIgnore]
        public ICollection<TestCase> TestCases { get; set; } = new List<TestCase>();

        public int? AssigneeId { get; set; }

        [JsonIgnore]
        public User? Assignee { get; set; }
    }
}
