using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using Morph.Models;

namespace Morph.Services
{
    public class BlobStorageService : IBlobStorageService
    {
        private readonly IOptions<AzureSettings> _azureSettings;
        private readonly ILogger<BlobStorageService> _logger;
        private readonly BlobServiceClient _blobServiceClient;
        private const string CONTAINER_NAME = "testcontainer"; // Configure as needed

        public BlobStorageService(
            IOptions<AzureSettings> azureSettings,
            ILogger<BlobStorageService> logger)
        {
            _azureSettings = azureSettings;
            _logger = logger;


            var storageAccountUrl = azureSettings.Value.BlobStorageAccountUrl;
            _blobServiceClient = new BlobServiceClient(new Uri(storageAccountUrl), new AzureCliCredential());
        }

        public async Task<string> UploadFileFromUrlAsync(string fileUrl, string fileName, string graphAccessToken)
        {
            try
            {
                using var httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", graphAccessToken);

                Stream fileStream;
                string contentType = "application/octet-stream";

                // For SharePoint URLs, use Graph API sharing endpoint
                if (fileUrl.Contains("sharepoint.com"))
                {
                    _logger.LogInformation("SharePoint URL detected, using Graph API shares endpoint");

                    // Encode the SharePoint URL for the shares API
                    // POST https://graph.microsoft.com/v1.0/shares/{shareIdOrEncodedSharingUrl}
                    var base64ShareUrl = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(fileUrl))
                        .TrimEnd('=')
                        .Replace('/', '_')
                        .Replace('+', '-');

                    var sharingUrl = $"https://graph.microsoft.com/v1.0/shares/u!{base64ShareUrl}/driveItem/content";

                    _logger.LogInformation("Using sharing URL: {SharingUrl}", sharingUrl);

                    var fileResponse = await httpClient.GetAsync(sharingUrl);

                    if (!fileResponse.IsSuccessStatusCode)
                    {
                        var errorContent = await fileResponse.Content.ReadAsStringAsync();
                        _logger.LogError("Graph API shares failed. Status: {StatusCode}, Error: {Error}",
                            fileResponse.StatusCode, errorContent);
                        throw new HttpRequestException($"Failed to download file via Graph shares: {fileResponse.StatusCode} - {errorContent}");
                    }

                    fileStream = await fileResponse.Content.ReadAsStreamAsync();
                    contentType = fileResponse.Content.Headers.ContentType?.ToString() ?? contentType;
                }
                else
                {
                    // Regular URL download
                    _logger.LogInformation("Downloading file from: {FileUrl}", fileUrl);
                    var fileResponse = await httpClient.GetAsync(fileUrl);

                    if (!fileResponse.IsSuccessStatusCode)
                    {
                        var errorContent = await fileResponse.Content.ReadAsStringAsync();
                        throw new HttpRequestException($"Failed to download file: {fileResponse.StatusCode} - {errorContent}");
                    }

                    fileStream = await fileResponse.Content.ReadAsStreamAsync();
                    contentType = fileResponse.Content.Headers.ContentType?.ToString() ?? contentType;
                }

                // Upload to blob storage
                var containerClient = _blobServiceClient.GetBlobContainerClient(CONTAINER_NAME);

                var blobName = $"{DateTime.UtcNow:yyyyMMdd}/{Guid.NewGuid()}_{fileName}";
                var blobClient = containerClient.GetBlobClient(blobName);

                _logger.LogInformation("Uploading file to blob storage: {BlobName}", blobName);

                var blobHttpHeaders = new BlobHttpHeaders { ContentType = contentType };
                await blobClient.UploadAsync(fileStream, new BlobUploadOptions
                {
                    HttpHeaders = blobHttpHeaders
                });

                await fileStream.DisposeAsync();

                var blobUrl = blobClient.Uri.ToString();
                _logger.LogInformation("File uploaded successfully to: {BlobUrl}", blobUrl);

                return blobUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file to blob storage: {FileName}", fileName);
                throw;
            }
        }
    }
}