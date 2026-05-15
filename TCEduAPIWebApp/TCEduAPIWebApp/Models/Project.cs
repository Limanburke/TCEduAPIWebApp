using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace TCEduAPIWebApp.Models
{
    public class Project : Entity
    {
        [Required(ErrorMessage = "Project name is a required field")]
        [StringLength(100)]
        [Display(Name = "Project name")]
        public string Name { get; set; } = null!;

        [Display(Name = "Description of the project")]
        public string? Description { get; set; }

        [Required]
        [DisplayName("Date of project creation")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; }
        public ICollection<UserProject> UserProjects { get; set; } = new List<UserProject>();
        public ICollection<UserStory> UserStories { get; set; } = new List<UserStory>();
    }
}
