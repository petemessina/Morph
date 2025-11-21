namespace Morph.Models
{
    public class AzureSettings
    {
        /// <summary>
        /// Gets or sets Microsoft Id.
        /// </summary>
        public string MicrosoftAppId { get; set; }

        /// <summary>
        /// Gets or sets Microsoft password.
        /// </summary>
        public string MicrosoftAppPassword { get; set; }

        /// <summary>
        /// Gets or sets Microsoft tenant Id.
        /// </summary>
        public string MicrosoftAppTenantId { get; set; }

        /// <summary>
        /// Graph API endpoint.
        /// </summary>
        public string GraphApiEndpoint { get; set; }

        /// <summary>
        /// Agent endpoint for the bot to connect to.
        /// </summary>
        public string AgentEndpoint { get; set; }

        public string BlobStorageAccountUrl { get; set; }
    }
}
