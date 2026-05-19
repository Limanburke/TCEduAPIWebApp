using TCEduAPIWebApp.Models;

namespace TCEduAPIWebApp.Services
{
    public class DataPortServiceFactory : IDataPortServiceFactory<TestCase>
    {
        public IExportService<TestCase> GetExportService(string contentType)
        {
            if (contentType is "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            {
                return new TestCaseExportService();
            }
            throw new NotImplementedException($"No export service implemented for {contentType}");
        }
    }
}