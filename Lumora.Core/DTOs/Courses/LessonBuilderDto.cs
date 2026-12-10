using System.ComponentModel.DataAnnotations;

namespace Lumora.Core.DTOs.Courses
{
    public class LessonBuilderDto
    {
        public string LessonId { get; set; }
        [Required,StringLength(250)]
        public string Title { get; set; } = null!;
        public int SortOrder { get; set; }
    }
}