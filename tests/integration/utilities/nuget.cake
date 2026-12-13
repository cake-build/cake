#load "./xunit.cake"

using System.Net;
using System.Net.Http;
using System.Text.Json;

/// <summary>
/// Validates a NuGet.org API key using the verify-scope protocol (nuget.org protocol 4.1.0).
/// </summary>
public static class NuGetVerifyScopeValidator
{
    private const string NuGetOrgBaseUrl = "https://www.nuget.org";

    /// <summary>
    /// Requests a verify-scope key with the API key, then verifies it, proving the API key is accepted by nuget.org.
    /// </summary>
    /// <param name="apiKey">The NuGet API key to validate.</param>
    /// <param name="packageId">A package ID owned by the NuGet account.</param>
    /// <param name="packageVersion">An optional package version.</param>
    /// <returns>The verify-scope key expiration from the create-verification-key response.</returns>
    public static async System.Threading.Tasks.Task<string> ValidateApiKeyAsync(string apiKey, string packageId, string packageVersion = null)
    {
        using var client = new HttpClient();

        var createVerificationKeyUrl = BuildVerifyScopeUrl(
            "/api/v2/package/create-verification-key",
            packageId,
            packageVersion);

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, createVerificationKeyUrl);
        createRequest.Headers.Add("X-NuGet-ApiKey", apiKey);

        using var createResponse = await client.SendAsync(createRequest);
        var createBody = await createResponse.Content.ReadAsStringAsync();

        Assert.True(
            createResponse.IsSuccessStatusCode,
            $"create-verification-key failed ({(int)createResponse.StatusCode} {createResponse.StatusCode}): {createBody}");

        using var createJson = JsonDocument.Parse(createBody);
        var verifyScopeKey = createJson.RootElement.GetProperty("Key").GetString();
        var expires = createJson.RootElement.GetProperty("Expires").GetString();

        Assert.False(string.IsNullOrWhiteSpace(verifyScopeKey), "create-verification-key response did not contain \"Key\".");
        Assert.False(string.IsNullOrWhiteSpace(expires), "create-verification-key response did not contain \"Expires\".");

        var verifyKeyUrl = BuildVerifyScopeUrl("/api/v2/verifykey", packageId, packageVersion);

        using var verifyRequest = new HttpRequestMessage(HttpMethod.Get, verifyKeyUrl);
        verifyRequest.Headers.Add("X-NuGet-ApiKey", verifyScopeKey);

        using var verifyResponse = await client.SendAsync(verifyRequest);

        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);

        return expires;
    }

    private static string BuildVerifyScopeUrl(string pathPrefix, string packageId, string packageVersion)
    {
        var encodedId = Uri.EscapeDataString(packageId);

        if (string.IsNullOrWhiteSpace(packageVersion))
        {
            return $"{NuGetOrgBaseUrl}{pathPrefix}/{encodedId}";
        }

        return $"{NuGetOrgBaseUrl}{pathPrefix}/{encodedId}/{Uri.EscapeDataString(packageVersion)}";
    }
}
