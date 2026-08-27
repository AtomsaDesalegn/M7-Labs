using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TmsApi.Tests;

public class CoursesApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CoursesApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCourses_ReturnsOkAndPagedJson()
    {
        // Act — pin the V2 URL
        var response = await _client.GetAsync("/api/v2.0/courses?page=1&pageSize=10");

        // Assert — check HTTP status 200 OK
        response.EnsureSuccessStatusCode();

        var jsonString = await response.Content.ReadAsStringAsync();
        Assert.False(string.IsNullOrEmpty(jsonString), "Response body was empty.");

        // Use JsonDocument for flexible and resilient response verification
        using var doc = JsonDocument.Parse(jsonString);
        var root = doc.RootElement;

        if (root.ValueKind == JsonValueKind.Array)
        {
            // Valid if it returns a direct array
            Assert.True(root.GetArrayLength() >= 0);
        }
        else if (root.ValueKind == JsonValueKind.Object)
        {
            // Valid if it returns a paged object containing a list/array property
            bool foundCollection = false;
            foreach (var property in root.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array)
                {
                    foundCollection = true;
                    break;
                }
            }
            Assert.True(foundCollection, "Response object did not contain a course collection array.");
        }
        else
        {
            Assert.Fail("Unexpected JSON structure returned from courses endpoint.");
        }
    }

    [Fact]
    public async Task CreateCourse_InvalidCode_ReturnsValidationError()
    {
        // Act — post invalid payload (empty code) to the V2 controller
        var response = await _client.PostAsJsonAsync("/api/v2.0/courses", new
        {
            code = "",
            title = "Intro to TMS Security",
            maxCapacity = 30
        });

        // Assert — validation failure returns 400 Bad Request or 422 Unprocessable Entity
        Assert.True(
            response.StatusCode is HttpStatusCode.BadRequest or
            HttpStatusCode.UnprocessableEntity);
    }
}