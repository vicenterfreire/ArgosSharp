namespace ArgosSharp.Domain.Entity
{
    public sealed class Artifact
    {
        public int Id { get; set; }
        public int JobExecutionId { get; set; }
        public string FileName { get; set; } = null!;
        public string ContentType { get; set; } = null!;
        public long Size { get; set; }
        public string StoragePath { get; set; } = null!;

        private Artifact() { }

        public Artifact(int jobExecId, string fileName, string contentType, long size, string storagePath)
        {
            ArgumentNullException.ThrowIfNullOrEmpty(fileName);
            ArgumentNullException.ThrowIfNullOrEmpty(contentType);
            ArgumentNullException.ThrowIfNullOrEmpty(storagePath);
            ArgumentOutOfRangeException.ThrowIfLessThan(size, 1, nameof(size));

            JobExecutionId = jobExecId;
            FileName = fileName;
            ContentType = contentType;
            Size = size;
            StoragePath = storagePath;
        }
    }
}
