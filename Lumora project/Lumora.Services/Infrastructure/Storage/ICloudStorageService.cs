namespace Lumora.Infrastructure.Storage
{
    public interface ICloudStorageService
    {
        Task<string> UploadVideoAsync(Stream fileStream, string fileName, string contentType);
        Task DeleteVideoAsync(string storageKey);
        Task<string> UploadImageAsync(Stream fileStream, string fileName);
        string GenerateTemporarySignedStreamingUrl(string storageKey, TimeSpan expiry);
        Task<string?> GetOriginalVideoUrlAsync(string storageKey);
    }
}
