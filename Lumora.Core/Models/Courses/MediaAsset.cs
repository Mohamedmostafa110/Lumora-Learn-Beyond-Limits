using System;
using System.Collections.Generic;
using System.Text;

namespace Lumora.Models
{
    public class MediaAsset
    {
        public string MediaAssetId { get; set; }
        public string StorageKey { get; set; } = null!;
        public string? ThumbnailKey { get; set; }
        public string? OriginalFileName { get; set; }
        public string? ContentType { get; set; }
        public long? SizeBytes { get; set; }
        public DateTime? UploadedAt { get; set; }
        public MediaProcessingStatus ProcessingStatus { get; set; }
        public string LessonId { get; set; }
        public Lesson Lesson { get; set; } = null!;
    }
}
