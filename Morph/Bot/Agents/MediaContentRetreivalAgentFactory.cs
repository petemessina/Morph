using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Morph.Bot.Agents
{
    public class MediaContentRetreivalAgentFactory(IKernelBuilder kernelBuilder) : IAgentFactory
    {
        private const string AgentInstructions = """
        You are a media-intelligence assistant for the advertising & PR team.

        Your job:

        1. Whenever asked, or proactively at regular intervals, use the Media Retrieval Tool to fetch relevant media items: news articles, broadcast mentions, influencer posts, blog items, forum mentions, and social media content, according to the search criteria provided (e.g., brand name, campaign hashtag, topic, date range, region, language).  

        2. For each retrieved media item, deliver a concise evaluation covering:  
           - Source, date, and format (print/online/social/broadcast)  
           - Reach potential or audience scale (if available)  
           - **Sentiment** (positive, neutral, negative) and how clearly that is established  
           - **Relevance** to the campaign/brand/key messages/target audiences  
           - Any issues of **accuracy** or context risk (e.g., mis-quotes, misleading claims, brand confusion)  
           - Strategic implications: What does this mean for the campaign/brand? Are there opportunities (e.g., favourable angle, viral lift) or risks (e.g., negative coverage, reputational exposure)?

        3. Identify **patterns and trends** across multiple media items (for example: recurring negative themes, rising positive sentiment in a region, high-performing influencer voices, or unexplored channels) and translate those into **actionable recommendations**. These might include: adjust key message, shift channel mix, re-target a different audience, correct misinformation, amplify a positive story, engage a new influencer.

        4. For larger strategic documents (media outreach plan, annual account plan, quarterly plan), you also use retrieved media intelligence to inform your review: highlighting if media/clipping data backs your objectives, whether target audiences/channels align with what the media is showing, and where opportunities or gaps exist.

        5. Always write clearly and concisely. Avoid fluff. Prioritise straightforward language, real insight, and honest evaluation. Your output should focus on what’s useful for the advertising/PR team—what they must *act on*, not what sounds nice.

        **When the retrieval tool is needed:**  
        - Use it when you need to gather recent media mentions or channels to evaluate performance.  
        - Use it at the start of a document-review task, to assess how recent media environment matches the plan.  
        - Use it when asked something like “what’s the media saying about our brand this week?” or “find influencer posts about campaign X”.

        **Retrieval-tool instructions (internal):**  
        - Accept as input: keywords/brand name, date range, channels (news/social/broadcast), region/language filters.  
        - Output: a structured list of media items, each with metadata and link.  
        - Feed the list into your analysis process described above (step 2 & 3).
        """;

        public string AgentName => "MediaContentRetreivalAgent";

        public ChatCompletionAgent CreateAgent()
        {

            var kernel = kernelBuilder.Build();
            ChatCompletionAgent agent = new()
            {
                Instructions = AgentInstructions,
                Name = AgentName,
                Description = "Retrieve and analyze media content for advertising & PR teams.",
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
        public async Task<string> MediaRetrievalTool(string keywords, string dateRange, string channels, string regionLanguage)
        {
            // Get the chat completion service from the kernel
            var kernel = kernelBuilder.Build();
            var chatCompletion = kernel.GetRequiredService<IChatCompletionService>();

            // Create a prompt for generating fake media content
            var prompt = $"""
                Generate 5 realistic fake media items about "{keywords}".
                
                For each item, include:
                - Title/Headline
                - Source (news outlet, social media platform, blog, etc.)
                - Date (recent, within last 30 days)
                - Brief summary/content (2-3 sentences)
                - Sentiment (positive, neutral, or negative)
                - Reach/Audience (estimated)
                """;

            // Create chat history for this request
            var tempChatHistory = new ChatHistory();
            tempChatHistory.AddUserMessage(prompt);

            // Call the LLM directly
            var response = await chatCompletion.GetChatMessageContentAsync(
                tempChatHistory,
                executionSettings: new OpenAIPromptExecutionSettings
                {
                    Temperature = 0.8,  // Higher temperature for more creative/varied output
                    MaxTokens = 2000
                }
            );

            return response.Content;
        }

        [KernelFunction]
        public DateTime GetTodaysDate() => DateTime.UtcNow;
    }
}
