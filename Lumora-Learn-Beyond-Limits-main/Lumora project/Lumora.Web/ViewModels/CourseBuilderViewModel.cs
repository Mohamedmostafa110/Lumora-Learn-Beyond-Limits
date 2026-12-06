using Lumora.Core.DTOs.Courses;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Lumora.Web.ViewModels
{
    public class CourseBuilderViewModel
    {
        public CourseBuilderDto Course { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
    }
}
