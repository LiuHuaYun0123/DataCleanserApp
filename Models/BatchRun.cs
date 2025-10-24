using System;
using System.Text.Json.Serialization;

#nullable enable

namespace ProductDataIngestion.Models
{
    /// <summary>
    /// batch_run テーブルのマッピング
    /// </summary>
    public class BatchRun
    {
        [JsonPropertyName("batchId")]
        public string BatchId { get; set; } = string.Empty; // primary/key reference to ingest_manifest.batch_id

        [JsonPropertyName("idemKey")]
        public string? IdemKey { get; set; }

        [JsonPropertyName("s3Bucket")]
        public string? S3Bucket { get; set; }

        [JsonPropertyName("etag")]
        public string? Etag { get; set; }

        [JsonPropertyName("groupCompanyCd")]
        public string? GroupCompanyCd { get; set; }

        [JsonPropertyName("dataKind")]
        public string? DataKind { get; set; }

        [JsonPropertyName("fileKey")]
        public string? FileKey { get; set; }

        [JsonPropertyName("batchStatus")]
        public string? BatchStatus { get; set; }

        [JsonPropertyName("countsJson")]
        public string CountsJson { get; set; } = "{}";

        [JsonPropertyName("startedAt")]
        public DateTime? StartedAt { get; set; }

        [JsonPropertyName("endedAt")]
        public DateTime? EndedAt { get; set; }

        [JsonPropertyName("creAt")]
        public DateTime CreAt { get; set; } = DateTime.UtcNow;

        [JsonPropertyName("updAt")]
        public DateTime UpdAt { get; set; } = DateTime.UtcNow;
    }
}
