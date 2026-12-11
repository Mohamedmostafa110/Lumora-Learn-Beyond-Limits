using Lumora.Common.Constants;
using Lumora.Extensions;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lumora.Controllers
{
    [Authorize(Roles = PlatformRoles.Admin)]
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
        public IActionResult Dashboard()
            => RedirectToAction("Index", "AdminDashboard");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveCourse(string courseId)
        {
            var userId = User.GetUserId();
            var admin = string.IsNullOrEmpty(userId)
                ? null
                : await _unitOfWork.Admins.FirstOrDefaultAsync(a => a.UserId == userId);

            if (admin == null)
            {
                return Forbid();
            }

            await _approvalService.ApproveCourseAsync(admin.AdminId, courseId);
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectCourse(string courseId, string feedback)
        {
            var userId = User.GetUserId();
            var admin = string.IsNullOrEmpty(userId)
                ? null
                : await _unitOfWork.Admins.FirstOrDefaultAsync(a => a.UserId == userId);

            if (admin == null)
            {
                return Forbid();
            }

            await _approvalService.RejectCourseAsync(admin.AdminId, courseId, feedback);
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpGet]
        public IActionResult CourseApprovals()
            => RedirectToAction("Index", "AdminCourseApprovals");

        [HttpGet]
        public IActionResult TaxonomyAndCoupons()
            => RedirectToAction("Index", "AdminTaxonomyAndCoupons");

        [HttpGet]
        public IActionResult UsersManagement()
            => RedirectToAction("Index", "AdminUsersManagement");
    }
}
