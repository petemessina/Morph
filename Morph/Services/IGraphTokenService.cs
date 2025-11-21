namespace Morph.Services
{
    /// <summary>
    /// Defines a contract for acquiring Microsoft Graph API access tokens for application authentication.
    /// This interface abstracts the token acquisition process and supports dependency injection for testability.
    /// </summary>
    public interface IGraphTokenService
    {
        /// <summary>
        /// Asynchronously acquires an access token for Microsoft Graph API using application credentials.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous token acquisition operation. 
        /// The task result contains a valid access token string that can be used in the Authorization header 
        /// of HTTP requests to Microsoft Graph API endpoints.
        /// </returns>
        Task<string> GetToken();
    }
}
