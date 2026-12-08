using Lumora.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Lumora.Core.DTOs.Courses
{
    public class CourseBuilderDto
    {
        public string? CourseId { get; set; }
        [Required, StringLength(250)]
        public string Title { get; set; }

        public string? Description { get; set; }
        public Difficulty Difficulty { get; set; }
        [Precision(18, 2)]
        public decimal Price { get; set; }
        [Precision(18, 2)]
        public decimal Discount { get; set; }
        public CourseStatus Status { get; set; }
        public string? CourseImageUrl { get; set; }

        public ICollection<Quiz> Quizzes { get; set; } = new List<Quiz>();
        [Required(ErrorMessage = "Category is required")]
        [MinLength(1, ErrorMessage = "Select at least one category.")]
        public List<string> CategoryIds { get; set; } = new();
        public List<SectionBuilderDto> Sections { get; set; } = new();

    }
}
