using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PesticideShop.Models
{
    public class MessageAttachment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MessageId { get; set; }

        [Required]
        [StringLength(500)]
        public string FileUrl { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        public long FileSize { get; set; }

        [Required]
        [StringLength(100)]
        public string ContentType { get; set; } = string.Empty;

        // Navigation properties
        [ForeignKey("MessageId")]
        public virtual Message Message { get; set; } = null!;

        // Computed properties
        [NotMapped]
        public string FileSizeFormatted => FormatFileSize(FileSize);

        [NotMapped]
        public bool IsImage => ContentType.StartsWith("image/");

        [NotMapped]
        public bool IsAudio => ContentType.StartsWith("audio/");

        [NotMapped]
        public bool IsVideo => ContentType.StartsWith("video/");

        [NotMapped]
        public bool IsDocument => ContentType.Contains("pdf") || 
                                  ContentType.Contains("word") || 
                                  ContentType.Contains("excel") || 
                                  ContentType.Contains("powerpoint");

        private static string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}
