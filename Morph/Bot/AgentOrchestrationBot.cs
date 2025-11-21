using Azure.Core;
using Microsoft.Agents.Builder;
using Microsoft.Agents.Builder.App;
using Microsoft.Agents.Builder.State;
using Microsoft.Agents.Core.Models;
using Microsoft.SemanticKernel.ChatCompletion;
using Morph.Models;
using Morph.Services;
using System.Diagnostics;

namespace Morph.Bot;

public class AgentOrchestrationBot : AgentApplication
{
    private readonly AgentOrchestrationService _agentOrchestrationService;
    private readonly IGraphGroupChatService _graphGroupChatService;
    private static readonly ActivitySource s_activitySource = new("Morph");

    public AgentOrchestrationBot(
        AgentApplicationOptions options,
        AgentOrchestrationService agentOrchestrationService,
        IGraphGroupChatService graphGroupChatService
    ) : base(options) {
        _graphGroupChatService = graphGroupChatService;
        _agentOrchestrationService = agentOrchestrationService;

        OnConversationUpdate(ConversationUpdateEvents.MembersAdded, WelcomeMessageAsync);
        OnActivity(ActivityTypes.Message, MessageActivityAsync, rank: RouteRank.Last);
    }

    protected async Task MessageActivityAsync(ITurnContext turnContext, ITurnState turnState, CancellationToken cancellationToken)
    {
        var botMentioned = turnContext.Activity.Entities?
            .OfType<Mention>()
            .Any(mention => mention.Mentioned?.Id == turnContext.Activity.Recipient.Id) ?? false;

        if (!botMentioned)
        {
            return;
        }

        using var activity = s_activitySource.StartActivity("AgentExecution");
        var agentResponse = await ExecuteAgent(turnContext, turnState);

        await turnContext.SendActivityAsync(MessageFactory.Text(agentResponse), cancellationToken);
    }

    protected async Task WelcomeMessageAsync(ITurnContext turnContext, ITurnState turnState, CancellationToken cancellationToken)
    {
        foreach (ChannelAccount member in turnContext.Activity.MembersAdded)
        {
            if (member.Id != turnContext.Activity.Recipient.Id)
            {
                await turnContext.SendActivityAsync(MessageFactory.Text("Hello and Welcome! I'm here to help with all your advertising needs!"), cancellationToken);
            }
        }
    }

    private async Task<string> ExecuteAgent(ITurnContext turnContext, ITurnState turnState)
    {
        string chatId = turnContext.Activity.Conversation.Id;

        if (chatId.Contains(";"))
        {
            chatId = chatId.Split(';')[0];
        }

        var (chatHistory, currentMessage) = await CreateChatHistory(chatId, turnContext.Activity.Recipient.Id);

        if (chatId.Contains(";"))
        {
            chatId = chatId.Split(';')[0];
        }

        return await _agentOrchestrationService.InvokeOrchestrationAsync(currentMessage, chatHistory);
    }

    private async Task<(ChatHistory chatHistory, string currentMessage)> CreateChatHistory(string chatId, string agentId)
    {
        List<ChatMessage> messages = await _graphGroupChatService.GetGroupChatMessagesAsync(chatId);
        ChatHistory chatHistory = new();

        if (agentId.Contains(":"))
        {
            agentId = agentId.Split(':')[1];
        }

        messages.Reverse();

        foreach (ChatMessage message in messages)
        {
            if (message.SenderId == agentId)
                chatHistory.AddAssistantMessage(message.Message);
            else
            {
                var userMessage = message.Message;
        
                // Add attachment URLs if present
                if (message.AttachmentUrls != null && message.AttachmentUrls.Any())
                {
                    userMessage += $"{Environment.NewLine}{Environment.NewLine}# Document urls{Environment.NewLine}";
                    foreach (var attachment in message.AttachmentUrls)
                    {
                        userMessage += $"- {attachment}{Environment.NewLine}";
                    }
                }

                chatHistory.AddUserMessage(userMessage);
            }
        }

        var currentMessage = chatHistory.Last();

        chatHistory.RemoveAt(chatHistory.Count - 1);
        return (chatHistory, currentMessage.Content);
    }
}