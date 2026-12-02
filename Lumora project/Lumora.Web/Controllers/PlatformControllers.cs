using Lumora.Common.Exceptions;
using Lumora.Core.Services.Interfaces;
using Lumora.DTOs.Orders;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Lumora.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Lumora.Controllers
{
    public class VerificationController : Controller
    {
        private readonly ICertificateVerificationService _verificationService;

        public VerificationController(ICertificateVerificationService verificationService)
        {
            _verificationService = verificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return View();
            }

            var result = await _verificationService.VerifyCertificateAsync(code);
            return View(result);
        }
    }

    public class CatalogController : Controller
    {
        private readonly ICourseCatalogService _catalogService;

        public CatalogController(ICourseCatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? categoryId, Difficulty? difficulty, string? searchTerm)
        {
            var courses = await _catalogService.GetCatalogCoursesAsync(categoryId, difficulty, searchTerm);
            return View(courses);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var course = await _catalogService.GetCourseDetailsAsync(id);
            if (course == null) return NotFound();
            return View(course);
        }
    }

    public class CheckoutController : Controller
    {
        private readonly ICheckoutService _checkoutService;

        public CheckoutController(ICheckoutService checkoutService)
        {
            _checkoutService = checkoutService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process([FromForm] CheckoutRequestDto request)
        {
            try
            {
                var summary = await _checkoutService.ProcessCheckoutAsync(request);
                return RedirectToAction("Confirmation", new { orderId = summary.OrderId });
            }
            catch (DuplicatePurchaseException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Index", "Catalog");
            }
            catch (InvalidCouponException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Index", "Catalog");
            }
        }

        [HttpGet]
        public IActionResult Confirmation(int orderId)
        {
            ViewBag.OrderId = orderId;
            return View();
        }
    }

    public class StudentController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public StudentController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard(string studentId = "1")
        {
            var enrollments = await _unitOfWork.Enrollments.GetStudentEnrollmentsWithProgressAsync(studentId);
            var certificates = await _unitOfWork.Certificates.GetCertificatesByStudentAsync(studentId);
            ViewBag.Certificates = certificates;
            return View(enrollments);
        }
    }

    public class InstructorController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICourseBuilderService _courseBuilderService;

        public InstructorController(IUnitOfWork unitOfWork , ICourseBuilderService _courseBuilderService)
        {
            _unitOfWork = unitOfWork;
            this._courseBuilderService = _courseBuilderService;
        }
       

        [HttpGet]
        public async Task<IActionResult> Dashboard(string instructorId = "")
        {
            var courses = await _unitOfWork.Courses.GetCoursesByInstructorAsync(instructorId);
            return View(courses);
        }


        #region Habiba
        private string CurrentInstructorId => "5cff5d2d-321e-456d-8ae2-31cf48685bb0";
        private async Task CategoriesDropdownsAsync(CourseBuilderViewModel vm)
        {
            var categories = await _unitOfWork.Categories.GetAllAsync();
            vm.Categories = categories
                .Select(c => new SelectListItem(c.Name, c.CategoryId))
                .ToList();
        }
        [HttpGet]
        public async Task<IActionResult> CourseBuilder(string? CourseId)
        {
            var vm = new CourseBuilderViewModel();
            if (!string.IsNullOrEmpty(CourseId))
            {
                var course = await _courseBuilderService.GetCourseAsync(CourseId, CurrentInstructorId);
                if (course == null) return NotFound();
                vm.Course = course;
            }
           await CategoriesDropdownsAsync(vm);
            return View(vm);
        }
        [HttpPost]
        public async Task<IActionResult> CourseBuilder(CourseBuilderViewModel vm )
        {
            if (!ModelState.IsValid)
            {
               await CategoriesDropdownsAsync(vm);
                return View(vm);
            }
            try
            {
                string CourseId;
                if (string.IsNullOrEmpty(vm.Course.CourseId)) // course is not created
                {
                    CourseId = await _courseBuilderService.CreateDraftAsync(vm.Course , CurrentInstructorId);
                }
                else // course is created already so you need to update it
                {
                    await _courseBuilderService.UpdateDraftAsync(vm.Course, CurrentInstructorId);
                    CourseId = vm.Course.CourseId;
                }
                TempData["Success"] = "Draft saved successfully.";
                return RedirectToAction(nameof(CourseBuilder), new { CourseId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await CategoriesDropdownsAsync(vm);
                return View(vm);
            }
            
        }

        [HttpPost]
        public async Task<IActionResult> AddSection(string CourseId , string title )
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Section title is required.";
            }
            else
            {
                try
                {
                    await _courseBuilderService.AddSectionAsync(CourseId, title, CurrentInstructorId);
                }
                catch (Exception ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> EditSectionTitle(string CourseId, string SectionId, string title)
        {
            if (string.IsNullOrEmpty(title))
            {
                TempData["Error"] = "Section Title is Required";
            }
            else
            {
                try
                {
                    await _courseBuilderService.UpdateSectionTitleAsync(SectionId, title, CurrentInstructorId);
                }
                catch (Exception ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }
        [HttpPost]
        public async Task<IActionResult> AddLesson(string CourseId, string SectionId , string title)
        {
            if (string.IsNullOrEmpty(title))
            {
                TempData["Error"] = "Lesson Title is Required";
            }
            else
            {
                try
                {
                    await _courseBuilderService.AddLessonAsync(SectionId, title, CurrentInstructorId);
                }
                catch (Exception ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }
        [HttpPost]
        public async Task<IActionResult> SubmitForReview(string CourseId)
        {
            try
            {
                await _courseBuilderService.SubmitForReviewAsync(CourseId, CurrentInstructorId);
                TempData["Success"] = "Course submitted for admin review.";
            }catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }
        public IActionResult EngagementQna()
        {
            return View();
        }
        public IActionResult MediaAndQuizBuilder()
        {
            return View();
        }
      #endregion
    }
        


    public class AdminController : Controller
    {
        private readonly IAdminApprovalService _approvalService;
        private readonly IUnitOfWork _unitOfWork;

        public AdminController(IAdminApprovalService approvalService, IUnitOfWork unitOfWork)
        {
            _approvalService = approvalService;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            ViewBag.PendingCourses = await _approvalService.GetPendingApprovalCoursesAsync();
            ViewBag.TotalOrders = await _unitOfWork.Orders.CountAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveCourse(string adminId, string courseId)
        {
            await _approvalService.ApproveCourseAsync(adminId, courseId);
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectCourse(string adminId, string courseId, string feedback)
        {
            await _approvalService.RejectCourseAsync(adminId, courseId, feedback);
            return RedirectToAction(nameof(Dashboard));
        }
    }
}
