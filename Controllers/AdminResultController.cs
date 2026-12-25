using System.Security.Claims;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniversityExamSystem.Models;
using UniversityExamSystem.Repositories;
using UniversityExamSystem.Services;

namespace UniversityExamSystem.Controllers
{
    //[Authorize(Policy = "RequireControllerRole")]
    public class AdminResultController : Controller
    {
        private readonly IResultRepository _resultRepo;
        private readonly IExaminationRepository _examRepo;
        private readonly IAcademicRepository _academicRepo;
        private readonly IQrCodeService _qrCodeService;

        public AdminResultController(
            IResultRepository resultRepo,
            IExaminationRepository examRepo,
            IAcademicRepository academicRepo,
            IQrCodeService qrCodeService)
        {
            _resultRepo = resultRepo;
            _examRepo = examRepo;
            _academicRepo = academicRepo;
            _qrCodeService = qrCodeService;
        }

        public async Task<IActionResult> Index()
        {
            int? collegeId = null;
            var userType = User.FindFirst("UserType")?.Value;
            bool isCollegeAdmin = string.Equals(userType, "CollegeAdmin", StringComparison.OrdinalIgnoreCase);

            if (isCollegeAdmin)
            {
                if (!int.TryParse(User.FindFirst("CollegeId")?.Value, out var myCollegeId))
                    return Forbid();

                collegeId = myCollegeId;
            }

            ViewBag.IsCollegeAdmin = isCollegeAdmin;

            var exams = await _examRepo.GetExaminationsAsync(collegeId);
            return View(exams);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process(int examId)
        {
            var userType = User.FindFirst("UserType")?.Value;
            if (string.Equals(userType, "CollegeAdmin", StringComparison.OrdinalIgnoreCase))
                return Forbid();

            try
            {
                int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int processedBy);
                await _resultRepo.ProcessResultsAsync(examId, processedBy);
                TempData["SuccessMessage"] = "Examination results calculated and processed successfully! You can now review the result ledger before publishing.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Failed to process results: {ex.Message}";
            }

            return RedirectToAction(nameof(ViewLedger), new { examId });
        }

        public async Task<IActionResult> ViewLedger(int examId, int? collegeId, int? programId)
        {
            var userType = User.FindFirst("UserType")?.Value;
            bool isCollegeAdmin = string.Equals(userType, "CollegeAdmin", StringComparison.OrdinalIgnoreCase);

            if (isCollegeAdmin)
            {
                if (!int.TryParse(User.FindFirst("CollegeId")?.Value, out var myCollegeId))
                    return Forbid();

                collegeId = myCollegeId;
            }

            ViewBag.IsCollegeAdmin = isCollegeAdmin;

            var exam = await _examRepo.GetExaminationByIdAsync(examId);
            if (exam == null) return NotFound();

            ViewBag.Examination = exam;
            ViewBag.Colleges = await _academicRepo.GetCollegesAsync();
            ViewBag.Programs = await _academicRepo.GetProgramsAsync();
            ViewBag.SelectedCollege = collegeId;
            ViewBag.SelectedProgram = programId;

            var results = await _resultRepo.GetResultsByExamAsync(examId, collegeId, programId);
            return View(results);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Publish(int examId, bool publish = true)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int publishedBy);
            await _resultRepo.PublishResultsAsync(examId, publishedBy, publish);
            TempData["SuccessMessage"] = publish 
                ? "Examination results PUBLISHED officially! Students can now check their results and download grade sheets online."
                : "Examination results UNPUBLISHED. Access revoked from public view.";

            return RedirectToAction(nameof(ViewLedger), new { examId });
        }

        public async Task<IActionResult> ExportExcel(int examId, int? collegeId, int? programId)
        {
            var dt = await _resultRepo.ExportResultsToDataTableAsync(examId, collegeId, programId);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add(dt, "Results");
            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var content = stream.ToArray();

            return File(
                content,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Results_Exam{examId}_{DateTime.Now:yyyyMMdd}.xlsx"
            );
        }

        public async Task<IActionResult> BulkGradeSheets(int examId, int? collegeId)
        {
            var exam = await _examRepo.GetExaminationByIdAsync(examId);
            ViewBag.Examination = exam;
            ViewBag.GradeScales = await _academicRepo.GetGradeScalesAsync();

            var results = await _resultRepo.GetResultsByExamAsync(examId, collegeId);
            foreach (var r in results)
            {
                if (!string.IsNullOrEmpty(r.GradeSheetQrCode))
                {
                    r.GradeSheetQrCodeBase64 = _qrCodeService.GenerateQrCodeBase64(r.GradeSheetQrCode);
                }
            }
            var infos = new Dictionary<int, TranscriptInfo>();
            foreach (var r in results)
            {
                var info = await _resultRepo.GetTranscriptInfoAsync(r.ResultId);
                if (info != null) infos[r.ResultId] = info;
            }
            ViewBag.TranscriptInfos = infos;

            // Photo ke liye (view ViewBag.StudentPhotos padhta hai, jo abhi set nahi ho raha)
            ViewBag.StudentPhotos = results
                .Where(r => !string.IsNullOrEmpty(r.RollNumber) && !string.IsNullOrEmpty(r.PhotoUrl))
                .GroupBy(r => r.RollNumber!)
                .ToDictionary(g => g.Key, g => g.First().PhotoUrl!);
            return View(results);
        }
    }
}
