using Lumora.DTOs.Courses;
using Lumora.DTOs.Home;
using Lumora.Infrastructure.Storage;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;

namespace Lumora.Services.Implementations
{
    public class CourseCatalogService : ICourseCatalogService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICloudStorageService _cloudStorage;

        public CourseCatalogService(IUnitOfWork unitOfWork, ICloudStorageService cloudStorage)
        {
            _unitOfWork = unitOfWork;
            _cloudStorage = cloudStorage;
        }

        public async Task<IReadOnlyList<CourseCardDto>> GetCatalogCoursesAsync(string? categoryId = null, Difficulty? difficulty = null, string? searchTerm = null)
        {
            var courses = await _unitOfWork.Courses.GetPublishedCoursesAsync(categoryId, difficulty, searchTerm);
            return courses
                .Select(c => new CourseCardDto
                {
                    CourseId = c.CourseId,
                    Title = c.Title,
                    CourseImageUrl = c.CourseImageUrl,
                    InstructorName = c.Instructor?.FullName ?? "Lumora Instructor",
                    Difficulty = c.Difficulty,
                    Price = c.Price,
                    Discount = c.Discount,
                    AverageRating = c.Reviews.Count > 0 ? Math.Round(c.Reviews.Average(r => r.Rating), 2) : 0.0,
                    TotalReviews = c.Reviews.Count,
                    LessonsCount = c.Lessons.Count,
                    EnrolledCount = c.Enrollments.Count(e => e.Status != EnrollmentStatus.Cancelled),
                    CreatedAt = c.CreatedAt,
                    CategoryIds = c.CourseCategories.Select(cc => cc.CategoryId).ToList(),
                    Categories = c.CourseCategories.Select(cc => cc.Category.Name).ToList(),
                    Tags = c.CourseTags.Select(ct => ct.Tag.Name).ToList()
                })
                .OrderByDescending(c => c.EnrolledCount)
                .ThenByDescending(c => c.AverageRating)
                .ThenByDescending(c => c.CreatedAt)
                .ToList();
        }

        public async Task<IReadOnlyList<CatalogCategoryFilterDto>> GetCatalogCategoriesAsync()
        {
            var categories = await _unitOfWork.Categories.GetAllAsync();
            var publishedCourses = await _unitOfWork.Courses.GetPublishedCoursesForLandingAsync();

            return categories
                .Select(cat => new CatalogCategoryFilterDto
                {
                    CategoryId = cat.CategoryId,
                    Name = cat.Name,
                    PublishedCoursesCount = publishedCourses.Count(c => c.CourseCategories.Any(cc => cc.CategoryId == cat.CategoryId))
                })
                .OrderByDescending(c => c.PublishedCoursesCount)
                .ThenBy(c => c.Name)
                .ToList();
        }

        public async Task<CourseDetailDto?> GetCourseDetailsAsync(string courseId, string? currentStudentId = null)
        {
            var course = await _unitOfWork.Courses.GetCourseWithFullCurriculumAsync(courseId);
            if (course == null || course.Status != CourseStatus.Published)
            {
                return null;
            }

            var orderedSections = course.Sections.OrderBy(s => s.SortOrder).ToList();
            var orderedLessons = orderedSections
                .SelectMany(s => s.Lessons.OrderBy(l => l.SortOrder))
                .ToList();

            var previewAsset = orderedLessons
                .SelectMany(l => l.MediaAssets)
                .FirstOrDefault(m => m.ProcessingStatus == MediaProcessingStatus.Ready);

            var previewVideoUrl = previewAsset != null
                ? _cloudStorage.GenerateTemporarySignedStreamingUrl(previewAsset.StorageKey, TimeSpan.FromHours(1))
                : null;

            var activeEnrolledCount = course.Enrollments.Count(e => e.Status != EnrollmentStatus.Cancelled);
            var totalReviews = course.Reviews.Count;
            var averageRating = totalReviews > 0 ? Math.Round(course.Reviews.Average(r => r.Rating), 2) : 0.0;

            var breakdown = new Dictionary<int, int>();
            for (int stars = 5; stars >= 1; stars--)
            {
                var count = course.Reviews.Count(r => r.Rating == stars);
                breakdown[stars] = totalReviews > 0 ? (int)Math.Round(count * 100.0 / totalReviews) : 0;
            }

            var instructorCourses = await _unitOfWork.Courses.GetInstructorCoursesWithDetailsAsync(course.InstructorId);
            var instructorPublishedCourses = instructorCourses
                .Where(c => c.Status == CourseStatus.Published)
                .ToList();

            var instructorStudentsCount = instructorPublishedCourses
                .SelectMany(c => c.Enrollments)
                .Where(e => e.Status != EnrollmentStatus.Cancelled)
                .Select(e => e.StudentId)
                .Distinct()
                .Count();

            var instructorReviews = instructorPublishedCourses.SelectMany(c => c.Reviews).ToList();
            var instructorAvgRating = instructorReviews.Count > 0
                ? Math.Round(instructorReviews.Average(r => r.Rating), 2)
                : 0.0;

            var isEnrolled = !string.IsNullOrWhiteSpace(currentStudentId) &&
                course.Enrollments.Any(e => e.StudentId == currentStudentId && e.Status != EnrollmentStatus.Cancelled);

            var currentReview = !string.IsNullOrWhiteSpace(currentStudentId)
                ? course.Reviews.FirstOrDefault(r => r.StudentId == currentStudentId)
                : null;

            return new CourseDetailDto
            {
                CourseId = course.CourseId,
                Title = course.Title,
                Description = course.Description,
                CourseImageUrl = course.CourseImageUrl,
                PreviewVideoUrl = previewVideoUrl,
                InstructorName = course.Instructor?.FullName ?? "Lumora Instructor",
                Difficulty = course.Difficulty,
                Price = course.Price,
                Discount = course.Discount,
                CreatedAt = course.CreatedAt,
                AverageRating = averageRating,
                TotalReviews = totalReviews,
                LessonsCount = orderedLessons.Count,
                EnrolledCount = activeEnrolledCount,
                InstructorCoursesCount = instructorPublishedCourses.Count,
                InstructorStudentsCount = instructorStudentsCount,
                InstructorAverageRating = instructorAvgRating,
                IsCurrentStudentEnrolled = isEnrolled,
                HasCurrentStudentReviewed = currentReview != null,
                CurrentStudentRating = currentReview?.Rating,
                CurrentStudentReviewBody = currentReview?.Body,
                RatingBreakdownPercents = breakdown,
                CategoryIds = course.CourseCategories.Select(cc => cc.CategoryId).ToList(),
                Categories = course.CourseCategories.Select(cc => cc.Category.Name).ToList(),
                Tags = course.CourseTags.Select(ct => ct.Tag.Name).ToList(),
                Reviews = course.Reviews
                    .OrderByDescending(r => r.CreatedAt)
                    .Select(r => new CourseReviewDto
                    {
                        ReviewId = r.ReviewId,
                        StudentName = r.Student?.FullName ?? "Lumora Student",
                        Rating = r.Rating,
                        Body = r.Body,
                        CreatedAt = r.CreatedAt,
                        HelpfulCount = r.Votes.Count(v => v.Helpful),
                        NotHelpfulCount = r.Votes.Count(v => !v.Helpful)
                    })
                    .ToList(),
                Sections = orderedSections.Select(s => new SectionDetailDto
                {
                    SectionId = s.SectionId,
                    Title = s.Title,
                    SortOrder = s.SortOrder,
                    Lessons = s.Lessons.OrderBy(l => l.SortOrder).Select(l => new LessonSummaryDto
                    {
                        LessonId = l.LessonId,
                        Title = l.Title,
                        SortOrder = l.SortOrder,
                        HasVideo = l.MediaAssets.Any(m => m.ProcessingStatus == MediaProcessingStatus.Ready)
                    }).ToList()
                }).ToList()
            };
        }

        public async Task<(bool Success, string Message)> SubmitReviewAsync(string studentId, string courseId, int rating, string? body)
        {
            if (string.IsNullOrWhiteSpace(studentId) || string.IsNullOrWhiteSpace(courseId))
                return (false, "Invalid review request.");

            if (rating < 1 || rating > 5)
                return (false, "Rating must be between 1 and 5 stars.");

            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null || course.Status != CourseStatus.Published)
                return (false, "Course not found.");

            var enrollments = await _unitOfWork.Enrollments.FindAsync(e => e.StudentId == studentId && e.CourseId == courseId);
            if (!enrollments.Any(e => e.Status != EnrollmentStatus.Cancelled))
                return (false, "You must be enrolled in this course to submit a review.");

            var cleanBody = string.IsNullOrWhiteSpace(body) ? null : body.Trim();
            var existing = await _unitOfWork.Reviews.FirstOrDefaultAsync(r => r.StudentId == studentId && r.CourseId == courseId);
            if (existing != null)
            {
                existing.Rating = rating;
                existing.Body = cleanBody;
                existing.CreatedAt = DateTime.UtcNow;
                _unitOfWork.Reviews.Update(existing);
                await _unitOfWork.CompleteAsync();
                return (true, "Your course review has been updated.");
            }

            await _unitOfWork.Reviews.AddAsync(new Review
            {
                ReviewId = Guid.NewGuid().ToString(),
                StudentId = studentId,
                CourseId = courseId,
                Rating = rating,
                Body = cleanBody,
                CreatedAt = DateTime.UtcNow
            });

            await _unitOfWork.CompleteAsync();
            return (true, "Thank you! Your review has been published.");
        }

        public async Task<(bool Success, int HelpfulCount, int NotHelpfulCount)> VoteReviewAsync(string studentId, string reviewId, bool helpful)
        {
            if (string.IsNullOrWhiteSpace(studentId) || string.IsNullOrWhiteSpace(reviewId))
                return (false, 0, 0);

            var review = await _unitOfWork.Reviews.GetByIdAsync(reviewId);
            if (review == null)
                return (false, 0, 0);

            var voteRepo = _unitOfWork.Repository<ReviewVote>();
            var existingVote = await voteRepo.FirstOrDefaultAsync(v => v.StudentId == studentId && v.ReviewId == reviewId);
            if (existingVote != null)
            {
                existingVote.Helpful = helpful;
                existingVote.CreatedAt = DateTime.UtcNow;
                voteRepo.Update(existingVote);
            }
            else
            {
                await voteRepo.AddAsync(new ReviewVote
                {
                    ReviewVoteId = Guid.NewGuid().ToString(),
                    StudentId = studentId,
                    ReviewId = reviewId,
                    Helpful = helpful,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _unitOfWork.CompleteAsync();

            var allVotes = await voteRepo.FindAsync(v => v.ReviewId == reviewId);
            return (true, allVotes.Count(v => v.Helpful), allVotes.Count(v => !v.Helpful));
        }

        public async Task<LandingPageDto> GetLandingPageAsync()
        {
            // Sequential awaits are required because a single scoped AppDbContext is not thread-safe.
            var totalStudents = await _unitOfWork.Students.CountAsync();
            var totalInstructors = await _unitOfWork.Instructors.CountAsync();
            var totalCertificates = await _unitOfWork.Certificates.CountAsync();
            var allCertificates = await _unitOfWork.Certificates.GetAllAsync();
            var allCategories = await _unitOfWork.Categories.GetAllAsync();
            var publishedCourses = await _unitOfWork.Courses.GetPublishedCoursesForLandingAsync();

            var nonCancelledEnrollments = publishedCourses
                .SelectMany(c => c.Enrollments)
                .Where(e => e.Status != EnrollmentStatus.Cancelled)
                .ToList();

            var completionRate = nonCancelledEnrollments.Count > 0
                ? Math.Round(nonCancelledEnrollments.Count(e => e.Status == EnrollmentStatus.Completed) * 100.0 / nonCancelledEnrollments.Count, 1)
                : 0.0;

            var mappedCourses = publishedCourses
                .Select(c =>
                {
                    var activeEnrolls = c.Enrollments.Where(e => e.Status != EnrollmentStatus.Cancelled).ToList();
                    var courseCompletion = activeEnrolls.Count > 0
                        ? Math.Round(activeEnrolls.Count(e => e.Status == EnrollmentStatus.Completed) * 100.0 / activeEnrolls.Count, 0)
                        : 0.0;

                    return new LandingCourseDto
                    {
                        CourseId = c.CourseId,
                        Title = c.Title,
                        Description = c.Description,
                        CourseImageUrl = c.CourseImageUrl,
                        InstructorName = c.Instructor?.FullName ?? "Lumora Instructor",
                        Difficulty = c.Difficulty,
                        Price = c.Price,
                        Discount = c.Discount,
                        AverageRating = c.Reviews.Count > 0 ? Math.Round(c.Reviews.Average(r => r.Rating), 2) : 0.0,
                        TotalReviews = c.Reviews.Count,
                        EnrolledCount = activeEnrolls.Count,
                        LessonsCount = c.Lessons.Count,
                        CompletionRatePercent = courseCompletion,
                        CategoryIds = c.CourseCategories.Select(cc => cc.CategoryId).ToList(),
                        CategoryNames = c.CourseCategories.Select(cc => cc.Category.Name).ToList()
                    };
                })
                .OrderByDescending(c => c.EnrolledCount)
                .ThenByDescending(c => c.AverageRating)
                .ThenByDescending(c => c.LessonsCount)
                .ToList();

            for (int i = 0; i < mappedCourses.Count && i < 3; i++)
            {
                if (mappedCourses[i].EnrolledCount > 0)
                    mappedCourses[i].IsBestseller = true;
            }

            var categoryDtos = allCategories
                .Select(cat => new LandingCategoryDto
                {
                    CategoryId = cat.CategoryId,
                    Name = cat.Name,
                    PublishedCoursesCount = publishedCourses.Count(c => c.CourseCategories.Any(cc => cc.CategoryId == cat.CategoryId))
                })
                .OrderByDescending(c => c.PublishedCoursesCount)
                .ThenBy(c => c.Name)
                .ToList();

            var topInstructors = publishedCourses
                .Where(c => c.Instructor != null)
                .GroupBy(c => c.InstructorId)
                .Select(g =>
                {
                    var inst = g.First().Instructor;
                    var instReviews = g.SelectMany(c => c.Reviews).ToList();
                    var uniqueStudents = g.SelectMany(c => c.Enrollments)
                        .Where(e => e.Status != EnrollmentStatus.Cancelled)
                        .Select(e => e.StudentId)
                        .Distinct()
                        .Count();

                    return new LandingInstructorDto
                    {
                        InstructorId = inst.InstructorId,
                        FullName = inst.FullName,
                        PublishedCoursesCount = g.Count(),
                        TotalStudents = uniqueStudents,
                        AverageRating = instReviews.Count > 0 ? Math.Round(instReviews.Average(r => r.Rating), 2) : 0.0
                    };
                })
                .OrderByDescending(i => i.TotalStudents)
                .ThenByDescending(i => i.AverageRating)
                .Take(4)
                .ToList();

            var sampleCerts = allCertificates
                .OrderByDescending(c => c.IssuedAt)
                .Take(2)
                .Select(c => c.VerificationId)
                .ToList();

            return new LandingPageDto
            {
                TotalStudents = totalStudents,
                TotalInstructors = totalInstructors,
                TotalPublishedCourses = publishedCourses.Count,
                TotalCertificates = totalCertificates,
                CompletionRatePercent = completionRate,
                HeroCourse = mappedCourses.FirstOrDefault(),
                FeaturedCourses = mappedCourses.Take(9).ToList(),
                Categories = categoryDtos,
                TopInstructors = topInstructors,
                SampleCertificateCodes = sampleCerts
            };
        }
    }
}
