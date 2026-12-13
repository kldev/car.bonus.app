using System.Net;
using System.Text.Json;

namespace Calculations.Api.Tests;

/// <summary>Reads responses as JSON and checks them by their text, so 12.00 is not accepted as 12 (same as the Quarkus contract).</summary>
internal static class Json
{
    extension(HttpResponseMessage response)
    {
        public async Task<JsonElement> ReadAsync(HttpStatusCode expected)
        {
            var text = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == expected, $"Expected {(int)expected}, got {(int)response.StatusCode}: {text}");
            return JsonElement.Parse(text);
        }

        /// <summary>Asserts application/problem+json with the given status and the first problem's code.</summary>
        public async Task ProblemAsync(HttpStatusCode status, string code)
        {
            var body = await response.ReadAsync(status);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(code, body.GetProperty("problems")[0].GetProperty("code").GetString());
        }
    }

    extension(JsonElement element)
    {
        /// <summary>A property's JSON text without quotes: "12.00", "OWN_CAR", "true", "null".</summary>
        public string Text(string property) => element.GetProperty(property).GetRawText().Trim('"');

        /// <summary><see cref="Text"/> of every element of an array.</summary>
        public IEnumerable<string> Texts(string property) => element.EnumerateArray().Select(e => e.Text(property));

        /// <summary>The "id" of a created resource, for the address methods of ApiEndpoints.</summary>
        public int Id() => element.GetProperty("id").GetInt32();
    }

    extension(HttpClient client)
    {
        public Task<HttpResponseMessage> PostJsonAsync(string path, object body) => client.PostAsJsonAsync(path, body);
    }
}
