using Microsoft.Agents.Core.Models;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;
using Morph.Models;

namespace Morph.Services
{
    public class GraphTranscriptService : IGraphTranscriptService
    {
        private readonly IOptions<AzureSettings> _azureSettings;
        private readonly IGraphTokenService _graphTokenService;
        private readonly ILogger<GraphTranscriptService> _logger;

        public GraphTranscriptService(
            IOptions<AzureSettings> azureSettings,
            IGraphTokenService graphTokenService,
            ILogger<GraphTranscriptService> logger
        )
        {
            _azureSettings = azureSettings;
            _graphTokenService = graphTokenService;
            _logger = logger;
        }

        public async Task<List<string>> GetMeetingTranscriptionsAsync(string meetingId, string organizerAadId)
        {
            try
            {
                string access_Token = await _graphTokenService.GetToken();
                _logger.LogInformation("Access Token retrieved");

                List<string> transcriptsContents = new();
                var getAllTranscriptsEndpoint = $"{this._azureSettings.Value.GraphApiEndpoint}/users/{organizerAadId}/onlineMeetings/{meetingId}/transcripts";
                var getAllTranscriptReq = new HttpRequestMessage(HttpMethod.Get, getAllTranscriptsEndpoint);
                getAllTranscriptReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access_Token);

                var client = new HttpClient();

                _logger.LogInformation("Requesting transcripts from endpoint");
                var response = await client.SendAsync(getAllTranscriptReq);

                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"Transcript endpoint status code: ${response.StatusCode}");

                var transcripts = (JObject.Parse(content)["value"]).ToObject<List<MeetingTranscripts>>();
                _logger.LogInformation($"Found {transcripts.Count} found");

                if (transcripts.Count > 0)
                {
                    foreach (var transcript in transcripts)
                    {
                        var getTranscriptEndpoint = $"{getAllTranscriptsEndpoint}/{transcript.Id}/content?$format=text/vtt";
                        var getTranscriptReq = new HttpRequestMessage(HttpMethod.Get, getTranscriptEndpoint);

                        getTranscriptReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access_Token);
                        _logger.LogInformation($"Requesting transcript content for transcript ID: {transcript.Id}");

                        var transcriptResponse = await client.SendAsync(getTranscriptReq);
                        var transcriptContent = await transcriptResponse.Content.ReadAsStringAsync();

                        _logger.LogInformation($"Transcript content retrieved for transcript ID: {transcript.Id}");
                        transcriptsContents.Add(transcriptContent);
                    }
                }

                return transcriptsContents;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving meeting transcriptions");
                throw;
            }
        }
    }
}
