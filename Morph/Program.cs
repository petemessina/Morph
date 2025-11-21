using Microsoft.Agents.Builder;
using Microsoft.Agents.Builder.App;
using Microsoft.Agents.Hosting.AspNetCore;
using Microsoft.Agents.Storage;
using Microsoft.SemanticKernel;
using Morph;
using Morph.Bot.Agents;
using Morph.Models;
using Morph.Services;
using OpenTelemetry;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using Azure.Monitor.OpenTelemetry.Exporter;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient("WebClient", client => client.Timeout = TimeSpan.FromSeconds(600));
builder.Services.AddHttpContextAccessor();
builder.Logging.AddConsole();
builder.Services.AddOptions<AzureSettings>()
    .Configure<IConfiguration>((botOptions, configuration) =>
    {
        botOptions.MicrosoftAppId = configuration.GetValue<string>("MicrosoftAppId");
        botOptions.MicrosoftAppPassword = configuration.GetValue<string>("MicrosoftAppPassword");
        botOptions.MicrosoftAppTenantId = configuration.GetValue<string>("MicrosoftAppTenantId");
        botOptions.GraphApiEndpoint = configuration.GetValue<string>("GraphApiEndpoint");
        botOptions.AgentEndpoint = configuration.GetValue<string>("AgentEndpoint");
        botOptions.BlobStorageAccountUrl = configuration.GetValue<string>("BlobStorageAccountUrl");
    });

var kernelBuilder = Kernel.CreateBuilder();

kernelBuilder.AddAzureOpenAIChatCompletion(
    builder.Configuration["AzureOpenAIDeploymentName"],
    builder.Configuration["AzureOpenAIEndpoint"],
    builder.Configuration["AzureOpenAIApiKey"]
);

// Register the Agent Factories
builder.Services.AddTransient<OrchestrationAgentFactory>();
builder.Services.AddTransient<MediaContentRetreivalAgentFactory>();
builder.Services.AddTransient<DocumentProcessingAgentFactory>();

// Register Semantic Kernel
builder.Services.AddTransient<IGraphTokenService, GraphTokenService>();
builder.Services.AddTransient<IGraphTranscriptService, GraphTranscriptService>();
builder.Services.AddTransient<IGraphGroupChatService, GraphGroupChatService>();
builder.Services.AddTransient<IBlobStorageService, BlobStorageService>();
builder.Services.AddTransient<AgentOrchestrationService>();
builder.Services.AddSingleton(sp => kernelBuilder);

// Register the AI service of your choice. AzureOpenAI and OpenAI are demonstrated...
var config = builder.Configuration.Get<ConfigOptions>();

builder.Services.AddAzureOpenAIChatCompletion(
    deploymentName: config.Azure.OpenAIDeploymentName,
    endpoint: config.Azure.OpenAIEndpoint,
    apiKey: config.Azure.OpenAIApiKey
);

//Setup Telemetry
AppContext.SetSwitch("Microsoft.SemanticKernel.Experimental.GenAI.EnableOTelDiagnosticsSensitive", true);
string applicationInsightsConnectionString = builder.Configuration["ApplicationInsightsConnectionString"];

var resourceBuilder = ResourceBuilder
    .CreateDefault()
    .AddService("Morph");

using var traceProvider = Sdk.CreateTracerProviderBuilder()
    .SetResourceBuilder(resourceBuilder)
    .AddSource("Microsoft.SemanticKernel*")
    .AddAzureMonitorTraceExporter(options => options.ConnectionString = applicationInsightsConnectionString)
    .AddAspNetCoreInstrumentation()
    .Build();

using var meterProvider = Sdk.CreateMeterProviderBuilder()
    .SetResourceBuilder(resourceBuilder)
    .AddMeter("Microsoft.SemanticKernel*")
    .AddAzureMonitorMetricExporter(options => options.ConnectionString = applicationInsightsConnectionString)
    .AddAspNetCoreInstrumentation()
    .Build();

// Add AspNet token validation
builder.Services.AddBotAspNetAuthentication(builder.Configuration);

// Register IStorage.  For development, MemoryStorage is suitable.
// For production Agents, persisted storage should be used so
// that state survives Agent restarts, and operate correctly
// in a cluster of Agent instances.
builder.Services.AddSingleton<IStorage, MemoryStorage>();

// Add AgentApplicationOptions from config.
builder.AddAgentApplicationOptions();

// Add AgentApplicationOptions.  This will use DI'd services and IConfiguration for construction.
builder.Services.AddTransient<AgentApplicationOptions>();

// Add the bot (which is transient)
builder.AddAgent<Morph.Bot.AgentOrchestrationBot>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/api/messages", async (HttpRequest request, HttpResponse response, IAgentHttpAdapter adapter, IAgent agent, CancellationToken cancellationToken) =>
{
    await adapter.ProcessAsync(request, response, agent, cancellationToken);
});

if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "Playground")
{
    app.MapGet("/", () => "Orchestration Bot");
    app.UseDeveloperExceptionPage();
    app.MapControllers().AllowAnonymous();
}
else
{
    app.MapControllers();
}

app.Run();