using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;
using Morph.Models;

namespace Morph.Services
{
    /// <summary>
    /// Service responsible for acquiring Microsoft Graph API access tokens using client credentials flow.
    /// This service implements the OAuth 2.0 client credentials grant to authenticate with Microsoft Graph
    /// on behalf of the application (daemon/service authentication).
    /// </summary>
    /// <remarks>
    /// This service uses the Microsoft Authentication Library (MSAL) to handle token acquisition
    /// and management. It's designed for server-to-server authentication scenarios where the application
    /// needs to access Microsoft Graph APIs without user interaction.
    /// </remarks>
    public class GraphTokenService : IGraphTokenService
    {
        private readonly IOptions<AzureSettings> _azureSettings;
        private readonly ILogger<GraphTokenService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="GraphTokenService"/> class.
        /// </summary>
        /// <param name="azureSettings">Configuration settings containing Azure AD application credentials and tenant information.</param>
        /// <param name="logger">Logger instance for tracking authentication events and potential issues.</param>
        /// <exception cref="ArgumentNullException">Thrown when any required parameter is null.</exception>
        public GraphTokenService(
            IOptions<AzureSettings> azureSettings,
            ILogger<GraphTokenService> logger
        )
        {
            _azureSettings = azureSettings ?? throw new ArgumentNullException(nameof(azureSettings));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Acquires an access token for Microsoft Graph API using the OAuth 2.0 client credentials flow.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the access token
        /// as a string that can be used to authenticate requests to Microsoft Graph API.
        /// </returns>
        /// <exception cref="MsalServiceException">
        /// Thrown when there are issues with the authentication service, such as invalid credentials,
        /// network connectivity problems, or service unavailability.
        /// </exception>
        /// <exception cref="MsalClientException">
        /// Thrown when there are client-side issues such as invalid configuration or malformed requests.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        /// Thrown when required Azure settings (App ID, password, or tenant ID) are null or empty.
        /// </exception>
        public async Task<string> GetToken()
        {
            // Validate required settings
            if (string.IsNullOrEmpty(_azureSettings.Value.MicrosoftAppId))
                throw new ArgumentNullException(nameof(_azureSettings.Value.MicrosoftAppId), "Microsoft App ID is required");

            if (string.IsNullOrEmpty(_azureSettings.Value.MicrosoftAppPassword))
                throw new ArgumentNullException(nameof(_azureSettings.Value.MicrosoftAppPassword), "Microsoft App Password is required");

            if (string.IsNullOrEmpty(_azureSettings.Value.MicrosoftAppTenantId))
                throw new ArgumentNullException(nameof(_azureSettings.Value.MicrosoftAppTenantId), "Microsoft App Tenant ID is required");

            // Build the confidential client application for daemon authentication
            IConfidentialClientApplication app = ConfidentialClientApplicationBuilder.Create(_azureSettings.Value.MicrosoftAppId)
                .WithClientSecret(_azureSettings.Value.MicrosoftAppPassword)
                .WithAuthority($"https://login.microsoftonline.com/{_azureSettings.Value.MicrosoftAppTenantId}")
                .WithRedirectUri("https://daemon") // Standard redirect URI for daemon applications
                .Build();

            // Define the required scopes for Microsoft Graph API access
            // The ".default" scope grants all application permissions assigned to the app in Azure AD
            string[] scopes = new string[] { "https://graph.microsoft.com/.default" };

            _logger.LogInformation("Acquiring token for Microsoft Graph API");

            try
            {
                // Acquire token using client credentials flow
                var result = await app.AcquireTokenForClient(scopes).ExecuteAsync();
                _logger.LogInformation("Token acquired successfully");

                return result.AccessToken;
            }
            catch (MsalServiceException ex)
            {
                _logger.LogError(ex, "Service error occurred while acquiring token. Error code: {ErrorCode}", ex.ErrorCode);
                throw;
            }
            catch (MsalClientException ex)
            {
                _logger.LogError(ex, "Client error occurred while acquiring token. Error code: {ErrorCode}", ex.ErrorCode);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while acquiring token");
                throw;
            }
        }
    }
}
