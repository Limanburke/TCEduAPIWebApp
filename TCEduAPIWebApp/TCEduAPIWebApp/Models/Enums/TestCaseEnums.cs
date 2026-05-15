using System;
using System.Collections.Generic;
using System.Text;

namespace TCEduAPIWebApp.Models.Enums
{
    public enum TestCasePriority
    {
        Low,
        Medium,
        High
    }
    public enum TestCaseSeverity
    {
        Minor,
        Major,
        Critical
    }
    public enum TestCaseStatus
    {
        Draft,
        InReview,
        Approved,
        Rejected
    }
}
