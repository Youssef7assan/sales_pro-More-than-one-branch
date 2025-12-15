using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;
using PesticideShop.Services;

namespace PesticideShop.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
        private readonly IEmployeeService _employeeService;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmployeeController> _logger;

        public EmployeeController(IEmployeeService employeeService, ApplicationDbContext context, ILogger<EmployeeController> logger)
        {
            _employeeService = employeeService;
            _context = context;
            _logger = logger;
        }

        // GET: Employee
        public async Task<IActionResult> Index(string? searchTerm, string? jobTitle, string? shift)
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى اختيار الفرع أولاً";
                return RedirectToAction("SelectBranch", "Branch");
            }

            IEnumerable<Employee> employees;

            if (!string.IsNullOrEmpty(searchTerm))
            {
                employees = await _employeeService.SearchEmployeesAsync(searchTerm, activeBranchId.Value);
            }
            else if (!string.IsNullOrEmpty(jobTitle))
            {
                employees = await _employeeService.GetEmployeesByJobTitleAsync(jobTitle, activeBranchId.Value);
            }
            else if (!string.IsNullOrEmpty(shift))
            {
                employees = await _employeeService.GetEmployeesByShiftAsync(shift, activeBranchId.Value);
            }
            else
            {
                employees = await _employeeService.GetEmployeesByBranchAsync(activeBranchId.Value);
            }

            ViewBag.SearchTerm = searchTerm;
            ViewBag.JobTitle = jobTitle;
            ViewBag.Shift = shift;
            ViewBag.ActiveBranchId = activeBranchId.Value;

            return View(employees);
        }

        // GET: Employee/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى اختيار الفرع أولاً";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var employee = await _employeeService.GetEmployeeByIdAsync(id.Value);
            if (employee == null)
            {
                return NotFound();
            }

            // Check if employee belongs to active branch
            if (employee.BranchId != activeBranchId.Value)
            {
                TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى هذا الموظف";
                return RedirectToAction(nameof(Index));
            }

            return View(employee);
        }

        // GET: Employee/Create
        public IActionResult Create()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى اختيار الفرع أولاً لإنشاء موظف";
                return RedirectToAction("SelectBranch", "Branch");
            }

            ViewBag.ActiveBranchId = activeBranchId.Value;
            return View();
        }

        // POST: Employee/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,PhoneNumber,AdditionalPhone,Age,JobTitle,Shift,Salary,HireDate,Notes,IsActive")] Employee employee)
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى اختيار الفرع أولاً لإنشاء موظف";
                return RedirectToAction("SelectBranch", "Branch");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    employee.BranchId = activeBranchId.Value;
                    employee.CreatedAt = DateTime.Now;
                    await _employeeService.CreateEmployeeAsync(employee);
                    TempData["SuccessMessage"] = "تم إنشاء الموظف بنجاح";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating employee");
                    TempData["ErrorMessage"] = "حدث خطأ أثناء إنشاء الموظف";
                }
            }

            ViewBag.ActiveBranchId = activeBranchId.Value;
            return View(employee);
        }

        // GET: Employee/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى اختيار الفرع أولاً";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var employee = await _employeeService.GetEmployeeByIdAsync(id.Value);
            if (employee == null)
            {
                return NotFound();
            }

            // Check if employee belongs to active branch
            if (employee.BranchId != activeBranchId.Value)
            {
                TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى هذا الموظف";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.ActiveBranchId = activeBranchId.Value;
            return View(employee);
        }

        // POST: Employee/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,PhoneNumber,AdditionalPhone,Age,JobTitle,Shift,Salary,HireDate,Notes,IsActive,BranchId,CreatedAt")] Employee employee)
        {
            if (id != employee.Id)
            {
                return NotFound();
            }

            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى اختيار الفرع أولاً";
                return RedirectToAction("SelectBranch", "Branch");
            }

            // Ensure employee belongs to active branch
            if (employee.BranchId != activeBranchId.Value)
            {
                TempData["ErrorMessage"] = "ليس لديك صلاحية لتعديل هذا الموظف";
                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                try
                {
                    employee.UpdatedAt = DateTime.Now;
                    await _employeeService.UpdateEmployeeAsync(employee);
                    TempData["SuccessMessage"] = "تم تحديث بيانات الموظف بنجاح";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await EmployeeExistsAsync(employee.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating employee");
                    TempData["ErrorMessage"] = "حدث خطأ أثناء تحديث بيانات الموظف";
                }
            }

            ViewBag.ActiveBranchId = activeBranchId.Value;
            return View(employee);
        }

        // GET: Employee/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى اختيار الفرع أولاً";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var employee = await _employeeService.GetEmployeeByIdAsync(id.Value);
            if (employee == null)
            {
                return NotFound();
            }

            // Check if employee belongs to active branch
            if (employee.BranchId != activeBranchId.Value)
            {
                TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى هذا الموظف";
                return RedirectToAction(nameof(Index));
            }

            return View(employee);
        }

        // POST: Employee/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى اختيار الفرع أولاً";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var employee = await _employeeService.GetEmployeeByIdAsync(id);
            if (employee == null)
            {
                return NotFound();
            }

            // Check if employee belongs to active branch
            if (employee.BranchId != activeBranchId.Value)
            {
                TempData["ErrorMessage"] = "ليس لديك صلاحية لحذف هذا الموظف";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                await _employeeService.DeleteEmployeeAsync(id);
                TempData["SuccessMessage"] = "تم حذف الموظف بنجاح";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting employee");
                TempData["ErrorMessage"] = "حدث خطأ أثناء حذف الموظف";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Employee/Statistics
        public async Task<IActionResult> Statistics()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى اختيار الفرع أولاً";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var totalEmployees = await _employeeService.GetEmployeesCountAsync(activeBranchId.Value);
            var activeEmployees = await _employeeService.GetActiveEmployeesCountAsync(activeBranchId.Value);
            var employeesByJobTitle = await _employeeService.GetEmployeesByJobTitleAsync(activeBranchId.Value);
            var employeesByShift = await _employeeService.GetEmployeesByShiftAsync(activeBranchId.Value);

            ViewBag.TotalEmployees = totalEmployees;
            ViewBag.ActiveEmployees = activeEmployees;
            ViewBag.EmployeesByJobTitle = employeesByJobTitle;
            ViewBag.EmployeesByShift = employeesByShift;
            ViewBag.ActiveBranchId = activeBranchId.Value;

            return View();
        }

        private async Task<bool> EmployeeExistsAsync(int id)
        {
            return await _context.Employees.AnyAsync(e => e.Id == id);
        }
    }
}
