using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Morph.Bot.Agents;

public class OrchestrationAgentFactory(IKernelBuilder kernelBuilder) : IAgentFactory
{
    public string AgentName => "AdvertisingAgent";

    public ChatCompletionAgent CreateAgent()
    {
        var kernel = kernelBuilder.Build();

        return new() {
            Instructions = "Given a media request triage it.",
            Name = AgentName,
            Description = "Handle customer requests.",
            Kernel = kernel,
            Arguments = new KernelArguments(new OpenAIPromptExecutionSettings()
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
            }),
        };
    }
}
