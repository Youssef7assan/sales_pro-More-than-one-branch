// Admin Setup JavaScript Functions

function quickSetup(type) {
    const usernameField = document.querySelector('input[name="Username"]');
    const emailField = document.querySelector('input[name="Email"]');
    const passwordField = document.querySelector('input[name="Password"]');
    const confirmPasswordField = document.querySelector('input[name="ConfirmPassword"]');
    
    const setups = {
        'admin': {
            username: 'admin',
            email: 'admin@pharaonic.com',
            password: 'Admin123!@#'
        },
        'manager': {
            username: 'manager',
            email: 'manager@pharaonic.com',
            password: 'Manager123!@#'
        },
        'superadmin': {
            username: 'superadmin',
            email: 'superadmin@pharaonic.com',
            password: 'SuperAdmin123!@#'
        }
    };
    
    const setup = setups[type];
    if (setup) {
        usernameField.value = setup.username;
        emailField.value = setup.email;
        passwordField.value = setup.password;
        confirmPasswordField.value = setup.password;
        
        // Add visual feedback
        const button = event.target.closest('button');
        button.classList.add('btn-success');
        button.innerHTML = '<i class="fas fa-check me-1"></i>تم التحديد';
        
        // Reset other buttons
        document.querySelectorAll('.btn-outline-primary, .btn-outline-success, .btn-outline-warning').forEach(btn => {
            if (btn !== button) {
                btn.classList.remove('btn-success');
                btn.innerHTML = btn.innerHTML.replace('تم التحديد', btn.textContent.trim());
            }
        });
        
        // Show success message
        showToast('تم ملء البيانات تلقائياً', 'success');
    }
}

// Toggle password visibility
function togglePassword(fieldId) {
    const field = document.getElementById(fieldId);
    const icon = document.getElementById(fieldId + 'Icon');
    
    if (field.type === 'password') {
        field.type = 'text';
        icon.classList.remove('fa-eye');
        icon.classList.add('fa-eye-slash');
    } else {
        field.type = 'password';
        icon.classList.remove('fa-eye-slash');
        icon.classList.add('fa-eye');
    }
}

// Show toast notification
function showToast(message, type = 'info') {
    const toast = document.createElement('div');
    toast.className = `alert alert-${type} alert-dismissible fade show position-fixed`;
    toast.style.cssText = 'top: 20px; right: 20px; z-index: 9999; min-width: 300px;';
    toast.innerHTML = `
        <i class="fas fa-${type === 'success' ? 'check-circle' : 'info-circle'} me-2"></i>
        ${message}
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    `;
    
    document.body.appendChild(toast);
    
    // Auto remove after 3 seconds
    setTimeout(() => {
        if (toast.parentNode) {
            toast.remove();
        }
    }, 3000);
}

// Form validation
function setupFormValidation(formId) {
    const form = document.getElementById(formId);
    if (!form) return;
    
    form.addEventListener('submit', function(e) {
        const username = document.querySelector('input[name="Username"]').value.trim();
        const email = document.querySelector('input[name="Email"]').value.trim();
        const password = document.querySelector('input[name="Password"]').value;
        const confirmPassword = document.querySelector('input[name="ConfirmPassword"]').value;
        
        if (!username || !email || !password || !confirmPassword) {
            e.preventDefault();
            showToast('يرجى ملء جميع الحقول المطلوبة', 'warning');
            return;
        }
        
        if (password !== confirmPassword) {
            e.preventDefault();
            showToast('كلمة المرور وتأكيدها غير متطابقتين', 'warning');
            return;
        }
        
        if (password.length < 8) {
            e.preventDefault();
            showToast('كلمة المرور يجب أن تكون 8 أحرف على الأقل', 'warning');
            return;
        }
        
        // Show loading state
        const submitBtn = this.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        submitBtn.innerHTML = '<i class="fas fa-spinner fa-spin me-2"></i>جاري الإنشاء...';
        submitBtn.disabled = true;
        
        // Re-enable button after 5 seconds (in case of error)
        setTimeout(() => {
            submitBtn.innerHTML = originalText;
            submitBtn.disabled = false;
        }, 5000);
    });
}

// Auto-focus on first field
function autoFocusFirstField() {
    document.addEventListener('DOMContentLoaded', function() {
        const firstField = document.querySelector('input[name="Username"]');
        if (firstField) {
            firstField.focus();
        }
    });
}
