using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AIQA.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestCaseController : ControllerBase
{
    private readonly string filePath =
        Path.Combine(Environment.GetEnvironmentVariable("AIQA_DATA_DIR") ?? Path.Combine(Path.GetTempPath(), "aiqa"), "testcases.json");

    [HttpGet]
    public IActionResult Get()
    {
        if (!System.IO.File.Exists(filePath))
            return Ok(new List<JsonElement>());

        string json = System.IO.File.ReadAllText(filePath);

        return Content(json, "application/json");
    }

    [HttpPost]
    public IActionResult Create([FromBody] JsonElement testCase)
    {
        Directory.CreateDirectory(
            Path.GetDirectoryName(filePath)!
        );

        List<JsonElement> testCases = ReadTestCases();

        testCases.Add(testCase);

        SaveTestCases(testCases);

        return Ok(new
        {
            success = true,
            message = "Test case saved successfully!"
        });
    }

    [HttpDelete("{testCaseId}")]
    public IActionResult Delete(string testCaseId)
    {
        List<JsonElement> testCases = ReadTestCases();

        int initialCount = testCases.Count;

        testCases.RemoveAll(tc =>
            tc.TryGetProperty("testCaseId", out JsonElement id)
            && id.GetString() == testCaseId
        );

        if (testCases.Count == initialCount)
            return NotFound("Test case not found.");

        SaveTestCases(testCases);

        return Ok(new
        {
            success = true,
            message = "Test case deleted successfully!"
        });
    }

    [HttpPut("{testCaseId}")]
    public IActionResult Update(
        string testCaseId,
        [FromBody] JsonElement updatedTestCase)
    {
        List<JsonElement> testCases = ReadTestCases();

        int index = testCases.FindIndex(tc =>
            tc.TryGetProperty("testCaseId", out JsonElement id)
            && id.GetString() == testCaseId
        );

        if (index == -1)
            return NotFound("Test case not found.");

        testCases[index] = updatedTestCase;

        SaveTestCases(testCases);

        return Ok(new
        {
            success = true,
            message = "Test case updated successfully!"
        });
    }

    private List<JsonElement> ReadTestCases()
    {
        if (!System.IO.File.Exists(filePath))
            return new List<JsonElement>();

        string json = System.IO.File.ReadAllText(filePath);

        return JsonSerializer.Deserialize<List<JsonElement>>(json)
            ?? new List<JsonElement>();
    }

    private void SaveTestCases(List<JsonElement> testCases)
    {
        string json = JsonSerializer.Serialize(
            testCases,
            new JsonSerializerOptions { WriteIndented = true }
        );

        System.IO.File.WriteAllText(filePath, json);
    }
}
