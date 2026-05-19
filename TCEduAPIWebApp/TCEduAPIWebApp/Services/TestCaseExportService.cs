using ClosedXML.Excel;
using TCEduAPIWebApp.Models;

namespace TCEduAPIWebApp.Services
{
    public class TestCaseExportService : IExportService<TestCase>
    {
        public async Task WriteToAsync(Stream stream, IEnumerable<TestCase> testCases, CancellationToken cancellationToken)
        {
            if (!stream.CanWrite || testCases == null)
            {
                throw new ArgumentException("Data cannot be written");
            }

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Test Cases");

            string[] header = ["ID", "User Story", "Name", "Steps", "Expected result", "Priority", "Severity", "Status"];
            for (int i = 0; i < header.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = header[i];
            }

            int rowIndex = 2;
            foreach (var tc in testCases)
            {
                worksheet.Cell(rowIndex, 1).Value = tc.Id;
                worksheet.Cell(rowIndex, 2).Value = tc.UserStory?.Title ?? "Without user story";
                worksheet.Cell(rowIndex, 3).Value = tc.Title;
                worksheet.Cell(rowIndex, 4).Value = tc.Steps;
                worksheet.Cell(rowIndex, 5).Value = tc.ExpectedResult;
                worksheet.Cell(rowIndex, 6).Value = tc.Priority.ToString();
                worksheet.Cell(rowIndex, 7).Value = tc.Severity.ToString();
                worksheet.Cell(rowIndex, 8).Value = tc.Status.ToString();

                rowIndex++;
            }

            worksheet.Columns().AdjustToContents();

            workbook.SaveAs(stream);
            await Task.CompletedTask;
        }
    }
}