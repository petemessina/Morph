namespace Morph.Models;

public record ChatMessage(
    string SenderId,
    string Message,
    List<string>? AttachmentUrls = null
);
