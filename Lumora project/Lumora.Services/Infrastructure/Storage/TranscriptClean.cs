using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

public static class TranscriptCleaner
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static string Clean(string rawCloudinaryJson, double minConfidence = 0.5)
    {
        if (string.IsNullOrWhiteSpace(rawCloudinaryJson))
            return string.Empty;

        var segments = JsonSerializer.Deserialize<List<CloudinaryTranscriptSegment>>(rawCloudinaryJson, _jsonOptions);

        if (segments is null || segments.Count == 0)
            return string.Empty;

        // 1. استخراج النص فقط وفلترة الجمل الفاضية أو اللي ثقتها قليلة
        var validLines = segments
            .Where(s => !string.IsNullOrWhiteSpace(s.Transcript) && s.Confidence >= minConfidence)
            .Select(s => s.Transcript.Trim());

        // 2. تجميع الجمل في نص واحد
        var joinedText = string.Join(" ", validLines);

        // 3. تنظيف أي مسافات زيادة أو سطور فاضية (مثلاً مسافتين ورا بعض يبقوا مسافة واحدة)
        var cleanText = Regex.Replace(joinedText, @"\s+", " ").Trim();

        return cleanText;
    }

    private class CloudinaryTranscriptSegment
    {
        [JsonPropertyName("transcript")]
        public string Transcript { get; set; } = string.Empty;

        [JsonPropertyName("confidence")]
        public double Confidence { get; set; }
    }
}