using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;

namespace PesticideShop.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly ApplicationDbContext _context;
        private readonly IActivityService _activityService;
        private readonly ILogger<EmployeeService> _logger;

        public EmployeeService(ApplicationDbContext context, IActivityService activityService, ILogger<EmployeeService> logger)
        {
            _context = context;
            _activityService = activityService;
            _logger = logger;
        }

        public async Task<IEnumerable<Employee>> GetAllEmployeesAsync(int? branchId = null)
        {
            var query = _context.Employees
                .Include(e => e.Branch)
                .AsQueryable();

            if (branchId.HasValue)
            {
                query = query.Where(e => e.BranchId == branchId.Value);
            }

            return await query
                .OrderBy(e => e.Name)
                .ToListAsync();
        }

        public async Task<Employee?> GetEmployeeByIdAsync(int id)
        {
            return await _context.Employees
                .Include(e => e.Branch)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<Employee> CreateEmployeeAsync(Employee employee)
        {
            try
            {
                employee.CreatedAt = DateTime.Now;
                _context.Employees.Add(employee);
                await _context.SaveChangesAsync();

                await _activityService.LogActivityAsync(
                    "System",
                    "EmployeeCreated",
                    $"تم إنشاء موظف جديد: {employee.Name}",
                    $"الوظيفة: {employee.JobTitle}, الشيفت: {employee.Shift}, الفرع: {employee.BranchId}",
                    "Employee"
                );

                _logger.LogInformation($"Employee created: {employee.Name} (ID: {employee.Id})");
                return employee;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating employee: {employee.Name}");
                throw;
            }
        }

        public async Task<Employee> UpdateEmployeeAsync(Employee employee)
        {
            try
            {
                employee.UpdatedAt = DateTime.Now;
                _context.Employees.Update(employee);
                await _context.SaveChangesAsync();

                await _activityService.LogActivityAsync(
                    "System",
                    "EmployeeUpdated",
                    $"تم تحديث بيانات الموظف: {employee.Name}",
                    $"الوظيفة: {employee.JobTitle}, الشيفت: {employee.Shift}, الفرع: {employee.BranchId}",
                    "Employee"
                );

                _logger.LogInformation($"Employee updated: {employee.Name} (ID: {employee.Id})");
                return employee;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating employee: {employee.Name}");
                throw;
            }
        }

        public async Task<bool> DeleteEmployeeAsync(int id)
        {
            try
            {
                var employee = await _context.Employees.FindAsync(id);
                if (employee == null)
                {
                    return false;
                }

                _context.Employees.Remove(employee);
                await _context.SaveChangesAsync();

                await _activityService.LogActivityAsync(
                    "System",
                    "EmployeeDeleted",
                    $"تم حذف الموظف: {employee.Name}",
                    $"الوظيفة: {employee.JobTitle}, الفرع: {employee.BranchId}",
                    "Employee"
                );

                _logger.LogInformation($"Employee deleted: {employee.Name} (ID: {employee.Id})");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting employee with ID: {id}");
                throw;
            }
        }

        public async Task<IEnumerable<Employee>> GetEmployeesByBranchAsync(int branchId)
        {
            return await _context.Employees
                .Include(e => e.Branch)
                .Where(e => e.BranchId == branchId)
                .OrderBy(e => e.Name)
                .ToListAsync();
        }

        public async Task<bool> IsEmployeeInBranchAsync(int employeeId, int branchId)
        {
            return await _context.Employees
                .AnyAsync(e => e.Id == employeeId && e.BranchId == branchId);
        }

        public async Task<int> GetEmployeesCountAsync(int? branchId = null)
        {
            var query = _context.Employees.AsQueryable();
            
            if (branchId.HasValue)
            {
                query = query.Where(e => e.BranchId == branchId.Value);
            }

            return await query.CountAsync();
        }

        public async Task<int> GetActiveEmployeesCountAsync(int? branchId = null)
        {
            var query = _context.Employees.Where(e => e.IsActive).AsQueryable();
            
            if (branchId.HasValue)
            {
                query = query.Where(e => e.BranchId == branchId.Value);
            }

            return await query.CountAsync();
        }

        public async Task<Dictionary<string, int>> GetEmployeesByJobTitleAsync(int? branchId = null)
        {
            var query = _context.Employees.AsQueryable();
            
            if (branchId.HasValue)
            {
                query = query.Where(e => e.BranchId == branchId.Value);
            }

            return await query
                .GroupBy(e => e.JobTitle)
                .Select(g => new { JobTitle = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.JobTitle, x => x.Count);
        }

        public async Task<Dictionary<string, int>> GetEmployeesByShiftAsync(int? branchId = null)
        {
            var query = _context.Employees.AsQueryable();
            
            if (branchId.HasValue)
            {
                query = query.Where(e => e.BranchId == branchId.Value);
            }

            return await query
                .GroupBy(e => e.Shift)
                .Select(g => new { Shift = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Shift, x => x.Count);
        }

        public async Task<IEnumerable<Employee>> SearchEmployeesAsync(string searchTerm, int? branchId = null)
        {
            var query = _context.Employees
                .Include(e => e.Branch)
                .Where(e => e.Name.Contains(searchTerm) || 
                           e.PhoneNumber.Contains(searchTerm) ||
                           e.JobTitle.Contains(searchTerm) ||
                           e.Shift.Contains(searchTerm))
                .AsQueryable();

            if (branchId.HasValue)
            {
                query = query.Where(e => e.BranchId == branchId.Value);
            }

            return await query
                .OrderBy(e => e.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<Employee>> GetEmployeesByJobTitleAsync(string jobTitle, int? branchId = null)
        {
            var query = _context.Employees
                .Include(e => e.Branch)
                .Where(e => e.JobTitle == jobTitle)
                .AsQueryable();

            if (branchId.HasValue)
            {
                query = query.Where(e => e.BranchId == branchId.Value);
            }

            return await query
                .OrderBy(e => e.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<Employee>> GetEmployeesByShiftAsync(string shift, int? branchId = null)
        {
            var query = _context.Employees
                .Include(e => e.Branch)
                .Where(e => e.Shift == shift)
                .AsQueryable();

            if (branchId.HasValue)
            {
                query = query.Where(e => e.BranchId == branchId.Value);
            }

            return await query
                .OrderBy(e => e.Name)
                .ToListAsync();
        }
    }
}
