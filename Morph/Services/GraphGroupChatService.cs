using Microsoft.Extensions.Options;
using Morph.Models;
using System.Text.Json;

namespace Morph.Services
{
    public class GraphGroupChatService(
        IOptions<AzureSettings> azureSettings,
        IGraphTokenService graphTokenService,
        IHttpClientFactory httpClientFactory,
        ILogger<GraphGroupChatService> logger
    ) : IGraphGroupChatService
    {
        public async Task<List<ChatMessage>> GetGroupChatMessagesAsync(string chatId)
        {
            var accessToken = await graphTokenService.GetToken();
            var response = await FetchChatMessagesAsync(chatId, accessToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to fetch chat messages. Status: {StatusCode}", response.StatusCode);
                return new List<ChatMessage>();
            }

            var content = await response.Content.ReadAsStringAsync();
            var messages = await ParseAndProcessMessagesAsync(content, accessToken);

            return messages;
        }

        private async Task<HttpResponseMessage> FetchChatMessagesAsync(string chatId, string accessToken)
        {
            var client = httpClientFactory.CreateClient();
            var endpoint = $"{azureSettings.Value.GraphApiEndpoint}/chats/{chatId}/messages";
            var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            return await client.SendAsync(request);
        }

        private async Task<List<ChatMessage>> ParseAndProcessMessagesAsync(string jsonContent, string accessToken)
        {
            var messageList = new List<ChatMessage>();

            using var json = JsonDocument.Parse(jsonContent);
            var messages = json.RootElement.GetProperty("value");

            foreach (var msg in messages.EnumerateArray())
            {
                var chatMessage = await ParseChatMessageAsync(msg, accessToken);
                if (chatMessage != null)
                {
                    messageList.Add(chatMessage);
                }
            }

            return messageList;
        }

        private async Task<ChatMessage?> ParseChatMessageAsync(JsonElement msg, string accessToken)
        {
            if (!msg.TryGetProperty("body", out var body) ||
                !body.TryGetProperty("content", out var msgContent))
            {
                return null;
            }

            var senderId = ExtractSenderId(msg);
            var text = msgContent.GetString() ?? string.Empty;
            var attachments = await ProcessMessageAttachmentsAsync(msg, accessToken);

            return new ChatMessage(senderId, text, attachments);
        }

        private string ExtractSenderId(JsonElement msg)
        {
            if (!msg.TryGetProperty("from", out var from))
            {
                return "UNKNOWN";
            }

            string? userId = null;
            if (from.TryGetProperty("user", out var user))
            {
                if (!string.IsNullOrEmpty(user.ToString()) && user.TryGetProperty("id", out var userIdElement))
                    userId = userIdElement.GetString();
            }

            if (!string.IsNullOrEmpty(userId))
            {
                return userId;
            }

            // Fall back to application ID
            string? applicationId = null;
            if (from.TryGetProperty("application", out var application))
            {
                if(!string.IsNullOrEmpty(application.ToString()) && application.TryGetProperty("id", out var appIdElement))
                    applicationId = appIdElement.GetString();
            }

            return applicationId ?? "UNKNOWN";
        }

        private async Task<List<string>?> ProcessMessageAttachmentsAsync(JsonElement msg, string accessToken)
        {
            if (!msg.TryGetProperty("attachments", out var attachments) ||
                attachments.GetArrayLength() == 0)
            {
                return null;
            }

            List<string> attachmentUrls = new();

            foreach (var attachment in attachments.EnumerateArray())
            {
                if (attachment.TryGetProperty("contentUrl", out var contentUrlElement))
                {
                    var contentUrl = contentUrlElement.GetString();

                    if (!string.IsNullOrEmpty(contentUrl))
                    {
                        attachmentUrls.Add(contentUrl);
                    }
                }
            }

            return attachmentUrls;
        }
    }
}