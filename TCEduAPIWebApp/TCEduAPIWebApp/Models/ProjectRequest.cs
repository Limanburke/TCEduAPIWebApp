using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;
using TCEduAPIWebApp.Models.Enums;

namespace TCEduAPIWebApp.Models
{
    public class ProjectRequest : Entity
    {
        [Required]
        public int UserId { get; set; }

        public User User { get; set; } = null!;
        [Required]
        public int ProjectId { get; set; }

        public Project Project { get; set; } = null!;
        [Display(Name = "Status of request")]
        public RequestStatus Status { get; set; }
        [Required]
        [DisplayName("Date of request")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; }
    }
}
