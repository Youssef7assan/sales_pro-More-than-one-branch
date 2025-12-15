using PesticideShop.Models;

namespace PesticideShop.Services
{
    public interface IPermissionService
    {
        Task<bool> HasPermissionAsync(string userId, string permission, int? branchId = null);
        Task<bool> IsBranchManagerAsync(string userId, int branchId);
        Task<bool> IsSuperAdminAsync(string userId);
        Task<bool> CanAccessBranchAsync(string userId, int branchId);
        Task<List<string>> GetUserPermissionsAsync(string userId, int? branchId = null);
        Task<List<int>> GetUserAccessibleBranchesAsync(string userId);
        Task<BranchUserType> GetUserTypeInBranchAsync(string userId, int branchId);
    }

    public static class Permissions
    {
        // Branch Management Permissions
        public const string BRANCH_VIEW = "branch.view";
        public const string BRANCH_CREATE = "branch.create";
        public const string BRANCH_EDIT = "branch.edit";
        public const string BRANCH_DELETE = "branch.delete";
        public const string BRANCH_ACTIVATE = "branch.activate";
        public const string BRANCH_DEACTIVATE = "branch.deactivate";

        // Product Management Permissions
        public const string PRODUCT_VIEW = "product.view";
        public const string PRODUCT_CREATE = "product.create";
        public const string PRODUCT_EDIT = "product.edit";
        public const string PRODUCT_DELETE = "product.delete";
        public const string PRODUCT_IMPORT = "product.import";
        public const string PRODUCT_EXPORT = "product.export";

        // Customer Management Permissions
        public const string CUSTOMER_VIEW = "customer.view";
        public const string CUSTOMER_CREATE = "customer.create";
        public const string CUSTOMER_EDIT = "customer.edit";
        public const string CUSTOMER_DELETE = "customer.delete";

        // Invoice Management Permissions
        public const string INVOICE_VIEW = "invoice.view";
        public const string INVOICE_CREATE = "invoice.create";
        public const string INVOICE_EDIT = "invoice.edit";
        public const string INVOICE_DELETE = "invoice.delete";
        public const string INVOICE_CANCEL = "invoice.cancel";
        public const string INVOICE_REFUND = "invoice.refund";

        // Cashier Permissions
        public const string CASHIER_ACCESS = "cashier.access";
        public const string CASHIER_SALE = "cashier.sale";
        public const string CASHIER_RETURN = "cashier.return";

        // Transfer Permissions
        public const string TRANSFER_VIEW = "transfer.view";
        public const string TRANSFER_CREATE = "transfer.create";
        public const string TRANSFER_APPROVE = "transfer.approve";
        public const string TRANSFER_REJECT = "transfer.reject";
        public const string TRANSFER_COMPLETE = "transfer.complete";

        // Employee Management Permissions
        public const string EMPLOYEE_VIEW = "employee.view";
        public const string EMPLOYEE_CREATE = "employee.create";
        public const string EMPLOYEE_EDIT = "employee.edit";
        public const string EMPLOYEE_DELETE = "employee.delete";

        // Reports Permissions
        public const string REPORT_VIEW = "report.view";
        public const string REPORT_SALES = "report.sales";
        public const string REPORT_INVENTORY = "report.inventory";
        public const string REPORT_FINANCIAL = "report.financial";
        public const string REPORT_BRANCH_COMPARISON = "report.branch_comparison";

        // User Management Permissions
        public const string USER_VIEW = "user.view";
        public const string USER_CREATE = "user.create";
        public const string USER_EDIT = "user.edit";
        public const string USER_DELETE = "user.delete";
        public const string USER_ASSIGN_BRANCH = "user.assign_branch";

        // System Administration Permissions
        public const string SYSTEM_ADMIN = "system.admin";
        public const string SYSTEM_SETTINGS = "system.settings";
        public const string SYSTEM_BACKUP = "system.backup";
        public const string SYSTEM_RESTORE = "system.restore";

        // Get all permissions for a user type
        public static List<string> GetPermissionsForUserType(BranchUserType userType)
        {
            return userType switch
            {
                BranchUserType.SuperAdmin => GetAllPermissions(),
                BranchUserType.BranchManager => GetBranchManagerPermissions(),
                BranchUserType.Cashier => GetCashierPermissions(),
                BranchUserType.Accountant => GetAccountantPermissions(),
                BranchUserType.Supervisor => GetSupervisorPermissions(),
                BranchUserType.RegularUser => GetRegularUserPermissions(),
                _ => new List<string>()
            };
        }

        private static List<string> GetAllPermissions()
        {
            return new List<string>
            {
                // Branch Management
                BRANCH_VIEW, BRANCH_CREATE, BRANCH_EDIT, BRANCH_DELETE, BRANCH_ACTIVATE, BRANCH_DEACTIVATE,
                // Product Management
                PRODUCT_VIEW, PRODUCT_CREATE, PRODUCT_EDIT, PRODUCT_DELETE, PRODUCT_IMPORT, PRODUCT_EXPORT,
                // Customer Management
                CUSTOMER_VIEW, CUSTOMER_CREATE, CUSTOMER_EDIT, CUSTOMER_DELETE,
                // Invoice Management
                INVOICE_VIEW, INVOICE_CREATE, INVOICE_EDIT, INVOICE_DELETE, INVOICE_CANCEL, INVOICE_REFUND,
                // Cashier
                CASHIER_ACCESS, CASHIER_SALE, CASHIER_RETURN,
                // Transfer
                TRANSFER_VIEW, TRANSFER_CREATE, TRANSFER_APPROVE, TRANSFER_REJECT, TRANSFER_COMPLETE,
                // Employee Management
                EMPLOYEE_VIEW, EMPLOYEE_CREATE, EMPLOYEE_EDIT, EMPLOYEE_DELETE,
                // Reports
                REPORT_VIEW, REPORT_SALES, REPORT_INVENTORY, REPORT_FINANCIAL, REPORT_BRANCH_COMPARISON,
                // User Management
                USER_VIEW, USER_CREATE, USER_EDIT, USER_DELETE, USER_ASSIGN_BRANCH,
                // System Administration
                SYSTEM_ADMIN, SYSTEM_SETTINGS, SYSTEM_BACKUP, SYSTEM_RESTORE
            };
        }

        private static List<string> GetBranchManagerPermissions()
        {
            return new List<string>
            {
                // Branch Management (limited to own branch)
                BRANCH_VIEW,
                // Product Management
                PRODUCT_VIEW, PRODUCT_CREATE, PRODUCT_EDIT, PRODUCT_DELETE, PRODUCT_IMPORT, PRODUCT_EXPORT,
                // Customer Management
                CUSTOMER_VIEW, CUSTOMER_CREATE, CUSTOMER_EDIT, CUSTOMER_DELETE,
                // Invoice Management
                INVOICE_VIEW, INVOICE_CREATE, INVOICE_EDIT, INVOICE_DELETE, INVOICE_CANCEL, INVOICE_REFUND,
                // Cashier
                CASHIER_ACCESS, CASHIER_SALE, CASHIER_RETURN,
                // Transfer
                TRANSFER_VIEW, TRANSFER_CREATE, TRANSFER_APPROVE, TRANSFER_REJECT, TRANSFER_COMPLETE,
                // Employee Management
                EMPLOYEE_VIEW, EMPLOYEE_CREATE, EMPLOYEE_EDIT, EMPLOYEE_DELETE,
                // Reports
                REPORT_VIEW, REPORT_SALES, REPORT_INVENTORY, REPORT_FINANCIAL,
                // User Management (limited to own branch)
                USER_VIEW, USER_CREATE, USER_EDIT, USER_DELETE, USER_ASSIGN_BRANCH
            };
        }

        private static List<string> GetCashierPermissions()
        {
            return new List<string>
            {
                // Product Management (view only)
                PRODUCT_VIEW,
                // Customer Management
                CUSTOMER_VIEW, CUSTOMER_CREATE, CUSTOMER_EDIT,
                // Invoice Management
                INVOICE_VIEW, INVOICE_CREATE, INVOICE_EDIT, INVOICE_CANCEL,
                // Cashier
                CASHIER_ACCESS, CASHIER_SALE, CASHIER_RETURN,
                // Transfer (view only)
                TRANSFER_VIEW,
                // Reports (limited)
                REPORT_VIEW, REPORT_SALES
            };
        }

        private static List<string> GetAccountantPermissions()
        {
            return new List<string>
            {
                // Product Management (view only)
                PRODUCT_VIEW,
                // Customer Management (view only)
                CUSTOMER_VIEW,
                // Invoice Management
                INVOICE_VIEW, INVOICE_EDIT, INVOICE_DELETE, INVOICE_CANCEL, INVOICE_REFUND,
                // Transfer (view only)
                TRANSFER_VIEW,
                // Reports
                REPORT_VIEW, REPORT_SALES, REPORT_INVENTORY, REPORT_FINANCIAL
            };
        }

        private static List<string> GetSupervisorPermissions()
        {
            return new List<string>
            {
                // Product Management
                PRODUCT_VIEW, PRODUCT_CREATE, PRODUCT_EDIT,
                // Customer Management
                CUSTOMER_VIEW, CUSTOMER_CREATE, CUSTOMER_EDIT,
                // Invoice Management
                INVOICE_VIEW, INVOICE_CREATE, INVOICE_EDIT,
                // Cashier
                CASHIER_ACCESS, CASHIER_SALE,
                // Transfer
                TRANSFER_VIEW, TRANSFER_CREATE,
                // Employee Management (view only)
                EMPLOYEE_VIEW,
                // Reports
                REPORT_VIEW, REPORT_SALES, REPORT_INVENTORY
            };
        }

        private static List<string> GetRegularUserPermissions()
        {
            return new List<string>
            {
                // Product Management (view only)
                PRODUCT_VIEW,
                // Customer Management (view only)
                CUSTOMER_VIEW,
                // Invoice Management (view only)
                INVOICE_VIEW,
                // Transfer (view only)
                TRANSFER_VIEW,
                // Reports (view only)
                REPORT_VIEW
            };
        }
    }
}
