using Morph.Models;

namespace Morph.Services
{
    public interface IGraphGroupChatService
    {
        Task<List<ChatMessage>> GetGroupChatMessagesAsync(string chatId);
    }
}
