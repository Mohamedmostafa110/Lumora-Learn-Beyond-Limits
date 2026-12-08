using System;
using System.Collections.Generic;
using System.Text;

namespace Lumora.Core.Services.Interfaces
{
    public interface IAiService
    {
        Task<string> AskAboutLessonAsync(string transcript, string studentQuestion);
    }
}
