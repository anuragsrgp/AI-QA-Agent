
using AIQA.API;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AIQA.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExcelExportController : ControllerBase
{
    private readonly string filePath =
        Path.Combine(Environment.GetEnvironmentVariable("AIQA_DATA_DIR") ?? Path.Combine(Path.GetTempPath(), "aiqa"), "testcases.json");

    [HttpGet("test-cases")]
    public IActionResult ExportTestCases()
    {
        if (!System.IO.File.Exists(filePath))
            return NotFound("Test case file not found.");

        string json = System.IO.File.ReadAllText(filePath);

        List<JsonElement> testCases;

        try
        {
            testCases = JsonSerializer.Deserialize<List<JsonElement>>(json)
                ?? new List<JsonElement>();
        }
        catch (JsonException)
        {
            return BadRequest("Invalid test case JSON file.");
        }

        if (testCases.Count == 0)
            return BadRequest("No test cases available for export.");

        using var workbook = new XLWorkbook();

        var worksheet = workbook.Worksheets.Add("Test Cases");

        string[] headers =
        {
            "Test Case ID",
            "Title",
            "Description",
            "Preconditions",
            "Test Steps",
            "Expected Result",
            "Test Type",
            "Priority"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        var header = worksheet.Range(1, 1, 1, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        header.Style.Alignment.WrapText = true;

        int row = 2;

        foreach (var testCase in testCases)
        {
            worksheet.Cell(row, 1).Value = GetValue(testCase, "testCaseId");
            worksheet.Cell(row, 2).Value = GetValue(testCase, "title");
            worksheet.Cell(row, 3).Value = GetValue(testCase, "description");
            worksheet.Cell(row, 4).Value = GetValue(testCase, "preconditions");
            worksheet.Cell(row, 5).Value = GetSteps(testCase);
            worksheet.Cell(row, 6).Value = GetValue(testCase, "expectedResult");
            worksheet.Cell(row, 7).Value = GetValue(testCase, "testType");
            worksheet.Cell(row, 8).Value = GetValue(testCase, "priority");

            row++;
        }

        worksheet.Columns().AdjustToContents();
        worksheet.Column(3).Width = 35;
        worksheet.Column(4).Width = 30;
        worksheet.Column(5).Width = 50;
        worksheet.Column(6).Width = 35;

        worksheet.Rows().Style.Alignment.WrapText = true;
        worksheet.SheetView.FreezeRows(1);
        worksheet.RangeUsed().SetAutoFilter();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "AI_Generated_TestCases.xlsx"
        );
    }

    private static string GetValue(JsonElement item, string property)
    {
        if (item.ValueKind == JsonValueKind.Object &&
            item.TryGetProperty(property, out var value))
        {
            return value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? ""
                : value.ToString();
        }

        return "";
    }

    private static string GetSteps(JsonElement item)
    {
        if (item.ValueKind == JsonValueKind.Object &&
            item.TryGetProperty("testSteps", out var steps))
        {
            if (steps.ValueKind == JsonValueKind.Array)
            {
                return string.Join(
                    Environment.NewLine,
                    steps.EnumerateArray().Select(step => step.ToString())
                );
            }

            return steps.ToString();
        }

        return "";
    }
}
