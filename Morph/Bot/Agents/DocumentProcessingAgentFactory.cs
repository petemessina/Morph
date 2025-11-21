using Azure.Core;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using Morph.Services;
using System.ComponentModel;
using System.Web;

namespace Morph.Bot.Agents
{
    public class DocumentProcessingAgentFactory(
        IKernelBuilder kernelBuilder,
        IBlobStorageService blobStorageService,
        IGraphTokenService graphTokenService
    ) : IAgentFactory {
        private const string AgentInstructions = """
        You are a document processing assistant for an agency.

        The document urls can be found under the heading '# Document urls' in the user's message.
        """;

        public string AgentName => "DocumentProcessingAgent";

        public ChatCompletionAgent CreateAgent()
        {
            var kernel = kernelBuilder.Build();
            ChatCompletionAgent agent = new()
            {
                Instructions = AgentInstructions,
                Name = AgentName,
                Description = "Process documents for an agency to be used for retrieval and additional context.",
                Kernel = kernel,
                Arguments = new KernelArguments(new OpenAIPromptExecutionSettings()
                {
                    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
                }),
            };

            agent.Kernel.Plugins.AddFromObject(this);

            return agent;
        }

        [KernelFunction]
        public async Task<string> ProcessDocumentAsync(
            [Description("The url to use to retreive the document.")]string documentUrl)
        {
            var graphAccessToken = await graphTokenService.GetToken();
            var fileName = HttpUtility.UrlDecode(Path.GetFileName(documentUrl));

            try
            {
                await blobStorageService.UploadFileFromUrlAsync(documentUrl, fileName, graphAccessToken);
                return $"Uploaded attachment {fileName} successfully.";
            }
            catch (Exception ex)
            {
                return $"Failed to upload attachment {fileName}";
            }
        }
    }
}
