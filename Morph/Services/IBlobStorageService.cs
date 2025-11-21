namespace Morph.Services
{
    public interface IBlobStorageService
    {
        Task<string> UploadFileFromUrlAsync(string fileUrl, string fileName, string graphAccessToken);
    }
}
