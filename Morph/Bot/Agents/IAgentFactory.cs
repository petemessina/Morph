using Microsoft.SemanticKernel.Agents;

namespace Morph.Bot.Agents;

public interface IAgentFactory
{
    ChatCompletionAgent CreateAgent();
    string AgentName { get; }
}
