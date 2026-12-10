using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Configuration;

namespace Lumora.Infrastructure.Storage
{
    public class CloudinaryStorageService : ICloudStorageService
    {
        private const string VideoFolder = "courses/videos";
        private const string ImageFolder = "courses/covers";

        private readonly ILogger<CloudinaryStorageService> _logger;
        private readonly Cloudinary? _cloudinary;

        public CloudinaryStorageService(ILogger<CloudinaryStorageService> logger, IConfiguration configuration)
        {
            _logger = logger;

            var cloudName = configuration["Cloudinary:CloudName"];
            var apiKey = configuration["Cloudinary:ApiKey"];
            var apiSecret = configuration["Cloudinary:ApiSecret"];

            if (string.IsNullOrWhiteSpace(cloudName) ||
                string.IsNullOrWhiteSpace(apiKey) ||
                string.IsNullOrWhiteSpace(apiSecret))
            {
                _logger.LogWarning(
                    "Cloudinary is not configured. Video uploads will be simulated until Cloudinary settings are provided.");
                return;
            }

            var account = new Account(cloudName, apiKey, apiSecret);
            _cloudinary = new Cloudinary(account);
            _cloudinary.Api.Secure = true;
            _cloudinary.Api.Timeout = 600_000; // 10 minutes
            _cloudinary.Api.Client.Timeout = TimeSpan.FromMinutes(10);
        }

        public async Task<string> UploadVideoAsync(Stream fileStream, string fileName, string contentType)
        {
            var safeFileName = Path.GetFileName(fileName);

            if (_cloudinary is null)
            {
                var simulatedKey = $"{VideoFolder}/{Guid.NewGuid():N}_{safeFileName}";
                _logger.LogInformation("Simulating video upload for file: {FileName} to key: {Key}", safeFileName, simulatedKey);
                await Task.Delay(50);
                return simulatedKey;
            }

            var uploadParams = new VideoUploadParams
            {
                File = new FileDescription(safeFileName, fileStream),
                Folder = VideoFolder,
                Type = "upload",
                Overwrite = false
            };

            uploadParams.AddCustomParam("auto_transcription", "{\"original_language\": \"ar\"}");

            const long chunkThresholdBytes = 10 * 1024 * 1024; // 10 MB
            const int chunkSizeBytes = 6 * 1024 * 1024;      // 6 MB chunks

            var result = fileStream.CanSeek && fileStream.Length > chunkThresholdBytes
                ? await _cloudinary.UploadLargeAsync(uploadParams, chunkSizeBytes)
                : await _cloudinary.UploadAsync(uploadParams);
            if (result.Error is not null)
            {
                throw new InvalidOperationException($"Cloudinary upload failed: {result.Error.Message}");
            }

            _logger.LogInformation("Uploaded {FileName} to Cloudinary as {PublicId}.", safeFileName, result.PublicId);
            return result.PublicId;
        }

        public async Task<string> UploadImageAsync(Stream fileStream, string fileName)
        {
            var safeFileName = Path.GetFileName(fileName);

            if (_cloudinary is null)
            {
                throw new InvalidOperationException(
                    "Cloudinary is not configured. Add the Cloudinary settings to appsettings.Development.json (or User Secrets) before uploading images.");
            }

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(safeFileName, fileStream),
                Folder = ImageFolder,
                Overwrite = false
            };

            var result = await _cloudinary.UploadAsync(uploadParams);
            if (result.Error is not null)
            {
                throw new InvalidOperationException($"Cloudinary image upload failed: {result.Error.Message}");
            }

            _logger.LogInformation("Uploaded image {FileName} to Cloudinary as {PublicId}.", safeFileName, result.PublicId);

            return result.SecureUrl?.ToString()
                ?? throw new InvalidOperationException("Cloudinary did not return a secure image URL.");
        }

        public async Task DeleteVideoAsync(string storageKey)
        {
            if (_cloudinary is null || string.IsNullOrWhiteSpace(storageKey))
            {
                return;
            }

            try
            {
                var result = await _cloudinary.DestroyAsync(new DeletionParams(storageKey)
                {
                    ResourceType = ResourceType.Video
                });

                if (result.Error is not null)
                {
                    _logger.LogWarning(
                        "Cloudinary delete failed for {PublicId}: {Message}",
                        storageKey,
                        result.Error.Message);
                    return;
                }

                _logger.LogInformation("Deleted Cloudinary video {PublicId}.", storageKey);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Cloudinary delete request failed for {PublicId}.", storageKey);
            }
        }

        public string GenerateTemporarySignedStreamingUrl(string storageKey, TimeSpan expiry)
        {
            if (_cloudinary is null)
            {
                return $"https://res.cloudinary.com/demo/video/upload/{storageKey}";
            }

            // Cloudinary signature-based URLs prove authenticity; time-limited expiry is
            // configured through token-based authentication in the Cloudinary dashboard.
            return _cloudinary.Api.UrlVideoUp.Signed(true).BuildUrl(storageKey);
        }

        /// <summary>
        /// Queries Cloudinary for the asset's original HTTPS URL using its stored PublicId.
        /// </summary>
        public async Task<string?> GetOriginalVideoUrlAsync(string storageKey)
        {
            if (_cloudinary is null || string.IsNullOrWhiteSpace(storageKey))
            {
                return null;
            }

            try
            {
                var result = await _cloudinary.GetResourceAsync(new GetResourceParams(storageKey)
                {
                    ResourceType = ResourceType.Video
                });

                if (result.Error is not null)
                {
                    _logger.LogWarning(
                        "Cloudinary GetResource failed for {PublicId}: {Message}",
                        storageKey,
                        result.Error.Message);
                    return null;
                }

                return result.SecureUrl?.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Cloudinary GetResource request failed for {PublicId}.", storageKey);
                return null;
            }
        }
    }
}
