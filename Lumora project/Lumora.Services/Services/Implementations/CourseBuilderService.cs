using Lumora.Core.DTOs.Courses;
using Lumora.Core.Services.Interfaces;
using Lumora.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Lumora.Services.Services.Implementations
{
    public class CourseBuilderService : ICourseBuilderService
    {
        public IUnitOfWork _unitOfWork;
        public ICloudStorageService _storage;
        public CourseBuilderService(IUnitOfWork _unitOfWork, ICloudStorageService storage)
        {
            this._unitOfWork = _unitOfWork;
            _storage = storage;
        } 
        public async Task<string> CreateDraftAsync(CourseBuilderDto courseBuilderDto, string instructorId)
        {
            ValidatePrices(courseBuilderDto);
            var c = new Course()
            {
                CourseId = Guid.NewGuid().ToString(),
                Title = courseBuilderDto.Title,
                Difficulty = courseBuilderDto.Difficulty,
                Description = courseBuilderDto.Description,
                Price = courseBuilderDto.Price,
                Status = CourseStatus.Draft,
                Discount = courseBuilderDto.Discount,
                InstructorId = instructorId,
                CreatedAt = DateTime.UtcNow
            };
            foreach(var categoryid in courseBuilderDto.CategoryIds.Distinct())
            {
                c.CourseCategories.Add(new CourseCategory
                {
                    CategoryId = categoryid,
                });
            }
            await _unitOfWork.Courses.AddAsync(c);
            await _unitOfWork.CompleteAsync();
            return c.CourseId;
        }
       
        public async Task<CourseBuilderDto?> GetCourseAsync(string courseId, string instructorId) // عشان اعمل ايدت
        {
           var course = await _unitOfWork.Courses.GetCourseWithFullCurriculumAsync(courseId);
           if (course == null || course.InstructorId != instructorId) return null;
            var CourseWithCategories = await _unitOfWork.Courses.GetCourseWithCategoriesAsync(courseId);
            return new CourseBuilderDto()
            {
                CourseId = course.CourseId,
                Title = course.Title,
                Discount = course.Discount,
                Price = course.Price,
                Difficulty = course.Difficulty,
                Description = course.Description,
                Status = course.Status,
                CourseImageUrl = course.CourseImageUrl,
                CategoryIds = CourseWithCategories.CourseCategories.Select(c => c.CategoryId).ToList(),
                Sections = course.Sections.Select(s => new SectionBuilderDto
                {
                    SectionId = s.SectionId,
                    Title = s.Title,
                    SortOrder = s.SortOrder,
                    Lessons = s.Lessons.Select(l=>new LessonBuilderDto
                    {
                        LessonId = l.LessonId,
                        Title = l.Title,
                        SortOrder = l.SortOrder,

                    }).ToList(),
                    QuizTitles = s.Quizzes.Select(q=>q.Title).ToList()
                }).ToList()
            };
            
                
        }

        public async Task UpdateDraftAsync(CourseBuilderDto courseBuilderDto, string instructorId)
        {
            ValidatePrices(courseBuilderDto);
            var course = await _unitOfWork.Courses.GetCourseWithCategoriesAsync(courseBuilderDto.CourseId!);
            if (course == null) throw new KeyNotFoundException("Course not found.");
            if (course.InstructorId !=  instructorId) throw new UnauthorizedAccessException("You can only edit your own courses.");

            course.Title = courseBuilderDto.Title;
            course.Difficulty = courseBuilderDto.Difficulty;
            course.Price = courseBuilderDto.Price;
            course.Discount =  courseBuilderDto.Discount;
            course.Description = courseBuilderDto.Description;
            var newIds = courseBuilderDto.CategoryIds.Distinct().ToList();

            var Removing = course.CourseCategories
                .Where(cc => !(newIds.Contains(cc.CategoryId)))
                .ToList();
            foreach (var cc in Removing)
                course.CourseCategories.Remove(cc);

            var existingIds = course.CourseCategories.Select(cc => cc.CategoryId).ToHashSet();
            foreach (var id in newIds.Where(id => !existingIds.Contains(id)))
                course.CourseCategories.Add(new CourseCategory { CategoryId = id });

            await _unitOfWork.CompleteAsync();
        }

      
        
        public async Task<string> AddSectionAsync(string courseId, string title, string instructorId)
        {
            await GetOwnedCourseAsync(courseId, instructorId);
            var course = await _unitOfWork.Courses.GetCourseWithFullCurriculumAsync(courseId);
            var next = (course.Sections.Any() ? course.Sections.Max(x => x.SortOrder) : 0) + 1;
            var section = new Section
            {
                SectionId = Guid.NewGuid().ToString(),
                CourseId = courseId,
                Title = title,
                SortOrder = next
            };
            await _unitOfWork.Repository<Section>().AddAsync(section);
            await _unitOfWork.CompleteAsync();
            return section.SectionId;
        
        
        }

        public async Task UpdateSectionTitleAsync(string sectionId, string title, string instructorId)
        {
            var section = await _unitOfWork.Repository<Section>().GetByIdAsync(sectionId);
            if (section == null) throw new KeyNotFoundException("Section not found.");
            await GetOwnedCourseAsync(section.CourseId, instructorId);
            section.Title = title;
            await _unitOfWork.CompleteAsync();

        }



        public async Task<string> AddLessonAsync(string sectionId, string title, string instructorId)
        {
            var section = await _unitOfWork.Repository<Section>().GetByIdAsync(sectionId);
            if (section == null) throw new KeyNotFoundException("Section not found.");
            await GetOwnedCourseAsync(section.CourseId, instructorId);
            var course = await _unitOfWork.Courses.GetCourseWithFullCurriculumAsync(section.CourseId);
            var lessons = course.Sections.FirstOrDefault(s => s.SectionId == sectionId).Lessons;
            var next = (lessons.Any() ? lessons.Max(l => l.SortOrder) : 0) + 1;

            var lesson = new Lesson
            {
                LessonId = Guid.NewGuid().ToString(),
                CourseId = section.CourseId,
                SectionId = sectionId,
                Title = title,
                SortOrder = next
            };
            await _unitOfWork.Repository<Lesson>().AddAsync(lesson);
            await _unitOfWork.CompleteAsync();
            return lesson.LessonId;
        }

        public async Task UpdateLessonTitleAsync(string lessonId, string title, string instructorId)
        {
            var lesson = await _unitOfWork.Repository<Lesson>().GetByIdAsync(lessonId);
            if (lesson == null) throw new KeyNotFoundException("Lesson not found.");
            await GetOwnedCourseAsync(lesson.CourseId, instructorId);

            lesson.Title = title;
            await _unitOfWork.CompleteAsync();
        }

        public async Task DeleteLessonAsync(string lessonId, string instructorId)
        {
            var lesson = await _unitOfWork.Repository<Lesson>().GetByIdAsync(lessonId);
            if (lesson == null) throw new KeyNotFoundException("Lesson not found.");
            await GetOwnedCourseAsync(lesson.CourseId, instructorId);

            await RemoveLessonDependenciesAsync(lessonId);

            _unitOfWork.Repository<Lesson>().Delete(lesson);
            await _unitOfWork.CompleteAsync();
        }

        public async Task DeleteSectionAsync(string sectionId, string instructorId)
        {
            var section = await _unitOfWork.Repository<Section>().GetByIdAsync(sectionId);
            if (section == null) throw new KeyNotFoundException("Section not found.");
            await GetOwnedCourseAsync(section.CourseId, instructorId);

            var lessons = await _unitOfWork.Repository<Lesson>().FindAsync(l => l.SectionId == sectionId);
            foreach (var lesson in lessons)
                await RemoveLessonDependenciesAsync(lesson.LessonId);

            var quizzes = await _unitOfWork.Repository<Quiz>().FindAsync(q => q.SectionId == sectionId);
            foreach (var quiz in quizzes)
                await RemoveQuizDependenciesAsync(quiz.QuizId);

            _unitOfWork.Repository<Lesson>().DeleteRange(lessons);
            _unitOfWork.Repository<Quiz>().DeleteRange(quizzes);
            _unitOfWork.Repository<Section>().Delete(section);
            await _unitOfWork.CompleteAsync();
        }

        public async Task UploadCourseImageAsync(string courseId, string fileName, Stream fileStream, string instructorId)
        {
            var course = await GetOwnedCourseAsync(courseId, instructorId);

            course.CourseImageUrl = await _storage.UploadImageAsync(fileStream, fileName);
            await _unitOfWork.CompleteAsync();
        }

        private async Task RemoveLessonDependenciesAsync(string lessonId)
        {
            var mediaAssets = await _unitOfWork.Repository<MediaAsset>().FindAsync(m => m.LessonId == lessonId);
            foreach (var mediaAsset in mediaAssets)
            {
                await _storage.DeleteVideoAsync(mediaAsset.StorageKey);
                _unitOfWork.Repository<MediaAsset>().Delete(mediaAsset);
            }

            var progresses = await _unitOfWork.Repository<LessonProgress>().FindAsync(p => p.LessonId == lessonId);
            _unitOfWork.Repository<LessonProgress>().DeleteRange(progresses);

            var bookmarks = await _unitOfWork.Repository<Bookmark>().FindAsync(b => b.LessonId == lessonId);
            _unitOfWork.Repository<Bookmark>().DeleteRange(bookmarks);

            var notes = await _unitOfWork.Repository<Note>().FindAsync(n => n.LessonId == lessonId);
            _unitOfWork.Repository<Note>().DeleteRange(notes);
        }

        private async Task RemoveQuizDependenciesAsync(string quizId)
        {
            var attempts = await _unitOfWork.Repository<QuizAttempt>().FindAsync(a => a.QuizId == quizId);
            if (attempts.Any())
            {
                var attemptIds = attempts.Select(a => a.QuizAttemptId).ToList();
                var answers = await _unitOfWork.Repository<AttemptAnswer>()
                    .FindAsync(x => attemptIds.Contains(x.QuizAttemptId));

                _unitOfWork.Repository<AttemptAnswer>().DeleteRange(answers);
                _unitOfWork.Repository<QuizAttempt>().DeleteRange(attempts);
            }

            var questions = await _unitOfWork.Repository<Question>().FindAsync(q => q.QuizId == quizId);
            if (questions.Any())
            {
                var questionIds = questions.Select(q => q.QuestionId).ToList();
                var options = await _unitOfWork.Repository<QuestionOption>()
                    .FindAsync(o => questionIds.Contains(o.QuestionId));

                _unitOfWork.Repository<QuestionOption>().DeleteRange(options);
                _unitOfWork.Repository<Question>().DeleteRange(questions);
            }
        }


        public async Task SubmitForReviewAsync(string courseId, string instructorId)
        {
            var course = await GetOwnedCourseAsync(courseId, instructorId);
            if (course.Status != CourseStatus.Draft)
                throw new InvalidOperationException("Only draft courses can be submitted.");

            var c = await _unitOfWork.Courses.GetCourseWithFullCurriculumAsync(courseId);
            if (!c.Sections.Any(s => s.Lessons.Any()))
                throw new InvalidOperationException("Add at least one section with a lesson before submitting.");
            if (!c.Sections.Any(s => s.Quizzes.Any()))
                throw new InvalidOperationException("Add at least one graded quiz before submitting.");

            course.Status = CourseStatus.PendingApproval;
            await _unitOfWork.CompleteAsync();
        }




        private async Task<Course>  GetOwnedCourseAsync(string courseId , string instructorId)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null) throw new KeyNotFoundException("Course not found.");
            if (course.InstructorId != instructorId) throw new UnauthorizedAccessException("You can only edit your own courses.");
            return course;
        }
        private static void ValidatePrices(CourseBuilderDto dto)
        {
            if (dto.Discount > dto.Price)
                throw new ArgumentException("Discounted price cannot exceed the base price.");
        }
    }
}
