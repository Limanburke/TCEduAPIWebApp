using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using TCEduAPIWebApp.Models.Enums;

namespace TCEduAPIWebApp.Models
{
    public class UserProject
    {
        [Required]
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        [Required]
        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;
        public ProjectRole Role { get; set; }
    }
}
