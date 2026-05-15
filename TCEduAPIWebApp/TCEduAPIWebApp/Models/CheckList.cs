using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace TCEduAPIWebApp.Models
{
    public class CheckList : Entity
    {
        [Required(ErrorMessage = "Check List title is a required field")]
        [StringLength(150)]
        public string Title { get; set; } = null!;

        [Required(ErrorMessage = "Field of tasks can't be empty")]
        public string Tasks { get; set; } = null!;

        [Required]
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        [Required]
        public int UserStoryId { get; set; }
        public UserStory UserStory { get; set; } = null!;
    }
}
