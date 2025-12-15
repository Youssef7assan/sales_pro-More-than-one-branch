using PesticideShop.Models;

namespace PesticideShop.Services
{
    public interface IEmployeeService
    {
        // CRUD Operations
        Task<IEnumerable<Employee>> GetAllEmployeesAsync(int? branchId = null);
        Task<Employee?> GetEmployeeByIdAsync(int id);
        Task<Employee> CreateEmployeeAsync(Employee employee);
        Task<Employee> UpdateEmployeeAsync(Employee employee);
        Task<bool> DeleteEmployeeAsync(int id);
        
        // Branch-specific operations
        Task<IEnumerable<Employee>> GetEmployeesByBranchAsync(int branchId);
        Task<bool> IsEmployeeInBranchAsync(int employeeId, int branchId);
        
        // Statistics
        Task<int> GetEmployeesCountAsync(int? branchId = null);
        Task<int> GetActiveEmployeesCountAsync(int? branchId = null);
        Task<Dictionary<string, int>> GetEmployeesByJobTitleAsync(int? branchId = null);
        Task<Dictionary<string, int>> GetEmployeesByShiftAsync(int? branchId = null);
        
        // Search and filtering
        Task<IEnumerable<Employee>> SearchEmployeesAsync(string searchTerm, int? branchId = null);
        Task<IEnumerable<Employee>> GetEmployeesByJobTitleAsync(string jobTitle, int? branchId = null);
        Task<IEnumerable<Employee>> GetEmployeesByShiftAsync(string shift, int? branchId = null);
    }
}
