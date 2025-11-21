namespace Morph.Services
{
    /// <summary>
    /// Defines a contract for retrieving Microsoft Teams meeting transcripts via Microsoft Graph API.
    /// This interface abstracts the process of fetching meeting transcription data and supports dependency injection for testability.
    /// </summary>
    public interface IGraphTranscriptService
    {
        /// <summary>
        /// Asynchronously retrieves all available transcripts for a specified Microsoft Teams meeting.
        /// </summary>
        /// <param name="meetingId">
        /// The unique identifier of the Teams meeting from Microsoft Graph. This should be the meeting ID
        /// that corresponds to the <c>MsGraphResourceId</c> from the Teams meeting information.
        /// </param>
        /// <param name="organizerAadId">
        /// The Azure Active Directory object ID of the meeting organizer. This is required to access
        /// the meeting transcripts through the Graph API user context.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous transcript retrieval operation.
        /// The task result contains a list of transcript content strings in VTT format.
        /// Each string represents a complete transcript file with timing information and speaker details.
        /// Returns an empty list if no transcripts are available for the meeting.
        /// </returns>
        Task<List<string>> GetMeetingTranscriptionsAsync(string meetingId, string organizerAadId);
    }
}
