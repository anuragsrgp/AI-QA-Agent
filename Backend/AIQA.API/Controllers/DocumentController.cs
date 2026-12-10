using Microsoft.AspNetCore.Mvc;
using DocumentFormat.OpenXml.Packaging;
using UglyToad.PdfPig;
using System.Text;
using System.Net.Http.Json;
using System.Text.Json;

namespace AIQA.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentController : ControllerBase
{
    private readonly string uploadPath =
        Path.Combine(Environment.GetEnvironmentVariable("AIQA_DATA_DIR") ?? Path.Combine(Path.GetTempPath(), "aiqa"), "Documents");

    private readonly string databasePath =
        Path.Combine(Environment.GetEnvironmentVariable("AIQA_DATA_DIR") ?? Path.Combine(Path.GetTempPath(), "aiqa"), "testcases.json");

    private readonly HttpClient httpClient = new();

    // Extract text from PDF, DOCX or TXT
    private string ExtractText(string filePath)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        if (extension == ".txt")
        {
            return System.IO.File.ReadAllText(filePath);
        }

        if (extension == ".pdf")
        {
            using var pdf = PdfDocument.Open(filePath);
            StringBuilder text = new();

            foreach (var page in pdf.GetPages())
            {
                text.AppendLine(page.Text);
            }

            return text.ToString();
        }

        if (extension == ".docx")
        {
            using var document = WordprocessingDocument.Open(filePath, false);

            return document.MainDocumentPart?
                .Document.Body?
                .InnerText ?? "";
        }

        throw new Exception("Unsupported file format.");
    }

    // Upload document
    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Please select a document.");

        string extension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        string[] allowedExtensions = { ".pdf", ".docx", ".txt" };

        if (!allowedExtensions.Contains(extension))
            return BadRequest("Only PDF, DOCX and TXT files are allowed.");

        if (file.Length > 10 * 1024 * 1024)
            return BadRequest("Maximum file size is 10 MB.");

        Directory.CreateDirectory(uploadPath);

        string fileName = $"{Guid.NewGuid()}{extension}";
        string fullPath = Path.Combine(uploadPath, fileName);

        using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return Ok(new
        {
            success = true,
            message = "Document uploaded successfully!",
            originalFileName = Path.GetFileName(file.FileName),
            savedFileName = fileName
        });
    }

    // Extract document text
    [HttpPost("extract")]
    public IActionResult Extract([FromBody] string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return BadRequest("File name is required.");

        string safeFileName = Path.GetFileName(fileName);
        string filePath = Path.Combine(uploadPath, safeFileName);

        if (!System.IO.File.Exists(filePath))
            return NotFound("Document not found.");

        try
        {
            string extractedText = ExtractText(filePath);

            return Ok(new
            {
                success = true,
                fileName = safeFileName,
                extractedText,
                characterCount = extractedText.Length
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                success = false,
                message = "Document extraction failed.",
                error = ex.Message
            });
        }
    }

    // Generate and save test cases using Gemma AI
    [HttpPost("generate-test-cases")]
    public async Task<IActionResult> GenerateTestCases(
        [FromBody] string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return BadRequest("File name is required.");

        string safeFileName = Path.GetFileName(fileName);
        string filePath = Path.Combine(uploadPath, safeFileName);

        if (!System.IO.File.Exists(filePath))
            return NotFound("Document not found.");

        try
        {
            string requirements = ExtractText(filePath);

            if (string.IsNullOrWhiteSpace(requirements))
                return BadRequest("No readable text found in document.");

            if (requirements.Length > 20000)
                requirements = requirements[..20000];

            string prompt = $$"""
            You are a professional software QA testing engineer.

            Analyze the software requirements carefully.

            STRICT RULES:
            1. Generate test cases ONLY for features explicitly mentioned.
            2. Do not invent additional features.
            3. Do not assume requirements that are not provided.
            4. Include positive, negative, functional and boundary cases
               wherever supported by the requirements.
            5. Do not create duplicate test cases.
            6. Use sequential unique testCaseId values.
            7. Keep all testSteps as an array of strings.
            8. If a detail is not specified, write "Not specified".
            9. Return only valid JSON.
            10. Do not include Markdown code fences or explanations.

            REQUIRED JSON FORMAT:
            [
                {
                    "testCaseId": "TC001",
                    "title": "Test case title",
                    "description": "Test case description",
                    "preconditions": "Required preconditions",
                    "testSteps": [
                        "Step 1",
                        "Step 2"
                    ],
                    "expectedResult": "Expected result",
                    "testType": "Functional",
                    "priority": "High"
                }
            ]

            SOFTWARE REQUIREMENTS:
            {{requirements}}
            """;

            var request = new
            {
                model = "gemma3:1b",
                prompt = prompt,
                stream = false,
                // Enforce a JSON ARRAY with the exact test-case structure.
                // Ollama's plain format="json" mode produces a JSON object,
                // which conflicts with the array validation below.
                format = new
                {
                    type = "array",
                    items = new
                    {
                        type = "object",
                        properties = new
                        {
                            testCaseId = new { type = "string" },
                            title = new { type = "string" },
                            description = new { type = "string" },
                            preconditions = new { type = "string" },
                            testSteps = new
                            {
                                type = "array",
                                items = new { type = "string" }
                            },
                            expectedResult = new { type = "string" },
                            testType = new { type = "string" },
                            priority = new { type = "string" }
                        },
                        required = new[]
                        {
                            "testCaseId", "title", "description", "preconditions",
                            "testSteps", "expectedResult", "testType", "priority"
                        },
                        additionalProperties = false
                    }
                },
                options = new
                {
                    temperature = 0.1,
                    num_predict = 2000
                }
            };

            using var response = await httpClient.PostAsJsonAsync(
                "http://localhost:11434/api/generate",
                request
            );

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "AI model request failed."
                });
            }

            string responseContent =
                await response.Content.ReadAsStringAsync();

            using var result = JsonDocument.Parse(responseContent);

            string generatedText =
                result.RootElement.GetProperty("response")
                    .GetString() ?? "";

            generatedText = generatedText.Trim();

            Console.WriteLine();
            Console.WriteLine("========== RAW AI RESPONSE ==========");
            Console.WriteLine(generatedText);
            Console.WriteLine("=====================================");
            Console.WriteLine();

            // Remove Markdown fences if returned by AI
            if (generatedText.StartsWith("```"))
            {
                int firstNewLine = generatedText.IndexOf('\n');

                if (firstNewLine >= 0)
                    generatedText = generatedText[(firstNewLine + 1)..];

                int lastFence = generatedText.LastIndexOf("```");

                if (lastFence >= 0)
                    generatedText = generatedText[..lastFence];
            }

            // Validate JSON
            using var generatedDocument =
                JsonDocument.Parse(generatedText);

            if (generatedDocument.RootElement.ValueKind !=
                JsonValueKind.Array)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "AI did not return a valid JSON array."
                });
            }

            // Read existing test cases
            Directory.CreateDirectory(
                Path.GetDirectoryName(databasePath)!
            );

            List<JsonElement> allTestCases = new();

            if (System.IO.File.Exists(databasePath))
            {
                string existingJson =
                    System.IO.File.ReadAllText(databasePath);

                if (!string.IsNullOrWhiteSpace(existingJson))
                {
                    allTestCases =
                        JsonSerializer.Deserialize<List<JsonElement>>(
                            existingJson
                        ) ?? new List<JsonElement>();
                }
            }

            // Add generated test cases
            int generatedCount = 0;

            foreach (JsonElement testCase in
                     generatedDocument.RootElement.EnumerateArray())
            {
                if (testCase.ValueKind != JsonValueKind.Object ||
                    !testCase.TryGetProperty("testCaseId", out _) ||
                    !testCase.TryGetProperty("title", out _) ||
                    !testCase.TryGetProperty("testSteps", out _))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "AI generated an invalid test case structure."
                    });
                }

                allTestCases.Add(testCase.Clone());
                generatedCount++;
            }

            // Save JSON file
            string savedJson = JsonSerializer.Serialize(
                allTestCases,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                }
            );

            System.IO.File.WriteAllText(databasePath, savedJson);

            return Ok(new
            {
                success = true,
                model = "gemma3:1b",
                fileName = safeFileName,
                totalGenerated = generatedCount,
                totalSaved = allTestCases.Count,
                generatedTestCases =
                    generatedDocument.RootElement.Clone()
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new
            {
                success = false,
                message = "Cannot connect to Ollama. Please check Ollama."
            });
        }
        catch (JsonException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = "AI returned invalid JSON.",
                error = ex.Message
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                message = "Test case generation failed.",
                error = ex.Message
            });
        }
    }
}
