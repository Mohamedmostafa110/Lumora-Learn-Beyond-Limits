using System;
using System.Collections.Generic;
using System.Text;

namespace Lumora.Core.DTOs.Ai
{
    public class AskLessonDto
    {
        public string LessonId { get; set; }
        public string Question { get; set; } = string.Empty;
    }
}
