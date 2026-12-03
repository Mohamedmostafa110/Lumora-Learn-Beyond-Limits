using Lumora.Core.DTOs.MediaQuizzes;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Lumora.Web.ViewModels
{
    public class MediaAndQuizBuilderViewModel
    {
        public MediaQuizCourseDto? Course { get; set; }
        public string? SelectedCourseId { get; set; }
        public List<SelectListItem> Courses { get; set; } = new();
    }
}
