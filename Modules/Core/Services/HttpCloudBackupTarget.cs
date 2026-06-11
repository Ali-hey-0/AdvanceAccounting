using System.Net.Http.Headers;
using System.Text.Json;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class HttpCloudBackupTarget(
    HttpClient httpClient,
    Uri uploadEndpoint,
    Func<CancellationToken, Task<string>> accessTokenProvider)
    : ICloudBackupTarget
{
    public async Task<string> UploadAsync(
        EncryptedBackupPackage package,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(package);

        var accessToken =
            await accessTokenProvider(cancellationToken);

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new InvalidOperationException(
                "The cloud access token provider returned an empty token.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            uploadEndpoint);
        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                accessToken);

        using var multipart = new MultipartFormDataContent();
        var metadata = JsonSerializer.Serialize(new
        {
            package.FileName,
            package.CreatedAtUtc,
            package.ContentType
        });
        multipart.Add(
            new StringContent(metadata),
            "metadata");
        var fileContent = new ByteArrayContent(package.Content);
        fileContent.Headers.ContentType =
            new MediaTypeHeaderValue(package.ContentType);
        multipart.Add(
            fileContent,
            "file",
            package.FileName);
        request.Content = multipart;

        using var response = await httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(
            cancellationToken);
        response.EnsureSuccessStatusCode();

        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return package.FileName;
        }

        try
        {
            using var document = JsonDocument.Parse(responseBody);
            var root = document.RootElement;

            foreach (var propertyName in new[]
                     {
                         "id",
                         "fileId",
                         "resourceId",
                         "name"
                     })
            {
                if (root.TryGetProperty(
                        propertyName,
                        out var value) &&
                    value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString() ?? package.FileName;
                }
            }
        }
        catch (JsonException)
        {
            return responseBody.Trim();
        }

        return package.FileName;
    }
}
