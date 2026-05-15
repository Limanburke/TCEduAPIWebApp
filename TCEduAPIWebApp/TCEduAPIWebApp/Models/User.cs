using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace TCEduAPIWebApp.Models
{
    public class User : IdentityUser<int>
    {
        public string? FullName { get; set; }

        public ICollection<UserProject> UserProjects { get; set; } = new List<UserProject>();

    }
}
