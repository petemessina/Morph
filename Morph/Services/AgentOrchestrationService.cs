using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration;
using Microsoft.SemanticKernel.Agents.Orchestration.Handoff;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.ChatCompletion;
using Morph.Bot.Agents;

namespace Morph.Services
{
    public class AgentOrchestrationService(
        OrchestrationAgentFactory orchestrationAgentFactory,
        MediaContentRetreivalAgentFactory mediaContentRetreivalAgentFactory,
        DocumentProcessingAgentFactory documentProcessingAgentFactory
    ) {
        public async Task<string> InvokeOrchestrationAsync(string userInput, ChatHistory chatHistory)
        {
            var message = "";
            InProcessRuntime runtime = new();
            ChatCompletionAgent orchestrationAgent = orchestrationAgentFactory.CreateAgent();
            ChatCompletionAgent mediaContentRetreivalAgent = mediaContentRetreivalAgentFactory.CreateAgent();
            ChatCompletionAgent documentProcessingAgent = documentProcessingAgentFactory.CreateAgent();
            HandoffOrchestration orchestrator = new(OrchestrationHandoffs
                .StartWith(orchestrationAgent)
                .Add(orchestrationAgent, mediaContentRetreivalAgent, documentProcessingAgent),
                orchestrationAgent, mediaContentRetreivalAgent,documentProcessingAgent
            );

            await runtime.StartAsync();

            if (chatHistory.Any())
                message += $"{Environment.NewLine}{Environment.NewLine}# Conversation History";

            foreach (var chatHistoryMessage in chatHistory)
            {
                message += chatHistoryMessage.Role == AuthorRole.User ?
                    $"{Environment.NewLine}User: {chatHistoryMessage.Content}" :
                    $"{Environment.NewLine}Assistant: {chatHistoryMessage.Content}";
            }

            message += $"{Environment.NewLine}{Environment.NewLine}User: {Environment.NewLine}{userInput}";

            OrchestrationResult<string> results = await orchestrator.InvokeAsync(message, runtime);
            string response = await results.GetValueAsync(TimeSpan.FromSeconds(300));

            return response;
        }
    }
}
