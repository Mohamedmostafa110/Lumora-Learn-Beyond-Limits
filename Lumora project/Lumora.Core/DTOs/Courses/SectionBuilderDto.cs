using System.ComponentModel.DataAnnotations;

namespace Lumora.Core.DTOs.Courses
{
    public class SectionBuilderDto
    {
        public string SectionId { get; set; }
        [Required,StringLength(250)]
        public string Title { get; set; } = null!;
        public int SortOrder { get; set; }
        public List<LessonBuilderDto> Lessons { get; set; } = new();
        public List<string> QuizTitles { get; set; } = new();
    }
}