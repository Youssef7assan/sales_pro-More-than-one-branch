// Products by Category Display System
class ProductCategoryDisplay {
    constructor() {
        this.setupCategoryDisplay();
        console.log('✅ Product Category Display Ready!');
    }

    async setupCategoryDisplay() {
        try {
            const resultsContainer = document.getElementById('nameSearchResults');
            if (!resultsContainer) {
                console.error('❌ Results container not found!');
                return;
            }

            // Show loading
            resultsContainer.style.display = 'block';
            resultsContainer.innerHTML = '<div class="text-center p-3">جاري تحميل المنتجات...</div>';

            // Load all products by category
            await this.loadAndDisplayProducts();

            console.log('✅ Category display setup complete');
        } catch (error) {
            console.error('❌ Setup error:', error);
        }
    }

    async loadAndDisplayProducts() {
        try {
            const response = await fetch('/Cashier/GetAllProductsByCategory');
            const data = await response.json();

            if (data.success && data.productsByCategory) {
                this.displayProductsByCategory(data.productsByCategory);
            } else {
                const resultsContainer = document.getElementById('nameSearchResults');
                resultsContainer.innerHTML = '<div class="text-center p-3 text-muted">لا توجد منتجات متوفرة</div>';
            }
        } catch (error) {
            console.error('❌ Load error:', error);
            const resultsContainer = document.getElementById('nameSearchResults');
            resultsContainer.innerHTML = '<div class="text-center p-3 text-danger">حدث خطأ في تحميل المنتجات</div>';
        }
    }

    displayProductsByCategory(productsByCategory) {
        const resultsContainer = document.getElementById('nameSearchResults');
        
        let html = '<div style="max-height: 600px; overflow-y: auto;">';
        
        // Create category sections
        Object.keys(productsByCategory).sort().forEach(categoryName => {
            const products = productsByCategory[categoryName];
            
            html += `
                <div class="category-section" style="margin-bottom: 20px;">
                    <h5 style="background: #f8f9fa; padding: 10px; margin: 0; border-radius: 5px; color: #495057; font-weight: bold;">
                        📂 ${categoryName} (${products.length} منتج)
                    </h5>
                    <div class="products-grid" style="display: grid; grid-template-columns: repeat(auto-fill, minmax(300px, 1fr)); gap: 10px; padding: 10px;">
            `;
            
            products.forEach(product => {
                html += `
                    <div class="product-card" style="border: 1px solid #dee2e6; border-radius: 8px; padding: 12px; background: white; cursor: pointer; transition: all 0.2s;"
                         onclick="addProductSafe(${product.id}, '${product.name.replace(/'/g, "\\'")}', ${product.price})"
                         onmouseover="this.style.boxShadow='0 2px 8px rgba(0,0,0,0.1)'; this.style.transform='translateY(-2px)'"
                         onmouseout="this.style.boxShadow='none'; this.style.transform='translateY(0)'">
                        <div style="font-weight: bold; font-size: 1.1em; color: #2c3e50; margin-bottom: 8px;">
                            ${product.name}
                        </div>
                        <div style="color: #6c757d; font-size: 0.9em; margin-bottom: 8px;">
                            <span style="display: inline-block; margin-right: 15px;">💰 ${product.price} ج.م</span>
                            <span style="display: inline-block; margin-right: 15px;">📦 ${product.quantity} قطعة</span>
                        </div>
                        ${product.color !== 'None' ? `<div style="font-size: 0.85em; color: #868e96; margin-bottom: 4px;">🎨 ${product.color}</div>` : ''}
                        ${product.size !== 'None' ? `<div style="font-size: 0.85em; color: #868e96; margin-bottom: 4px;">📏 ${product.size}</div>` : ''}
                        ${product.qrCode ? `<div style="font-size: 0.8em; color: #adb5bd; font-family: monospace;">🔗 ${product.qrCode}</div>` : ''}
                        <div style="margin-top: 10px; padding: 6px 12px; background: #28a745; color: white; border-radius: 4px; text-align: center; font-size: 0.9em;">
                            ➕ إضافة للسلة
                        </div>
                    </div>
                `;
            });
            
            html += `
                    </div>
                </div>
            `;
        });
        
        html += '</div>';
        
        resultsContainer.innerHTML = html;
    }

    refreshProducts() {
        this.loadAndDisplayProducts();
    }
}

// Safe product addition for category display
window.addProductSafe = (productId, productName, productPrice) => {
    const now = Date.now();
    const addKey = `${productId}`;
    
    // Initialize tracking if not exists
    if (!window.categoryProductTracker) {
        window.categoryProductTracker = {};
    }
    
    // Check if this product was added recently (within 2 seconds)
    if (window.categoryProductTracker[addKey] && (now - window.categoryProductTracker[addKey]) < 2000) {
        console.log(`⚠️ Product ${productName} was added recently, ignoring duplicate`);
        return;
    }
    
    // Check global adding flag
    if (window.addingProduct) {
        console.log('⚠️ Already adding a product, please wait...');
        return;
    }
    
    // Set flags
    window.addingProduct = true;
    window.categoryProductTracker[addKey] = now;
    
    console.log(`🛒 Category: Adding ${productName}`);
    
    try {
        if (window.addProductToCart) {
            window.addProductToCart(productId, productName, productPrice);
        }
    } catch (error) {
        console.error('Error adding product:', error);
    } finally {
        // Reset global flag after 2 seconds
        setTimeout(() => {
            window.addingProduct = false;
        }, 2000);
    }
};

// Initialize category display when DOM is ready
let categoryDisplay;
document.addEventListener('DOMContentLoaded', () => {
    // Wait a bit for other scripts to load
    setTimeout(() => {
        categoryDisplay = new ProductCategoryDisplay();
    }, 1000);
});

// Function to refresh the display
window.refreshCategoryProducts = () => {
    if (categoryDisplay) {
        categoryDisplay.refreshProducts();
    }
};

// Function for quick category navigation
window.scrollToCategory = () => {
    const categories = document.querySelectorAll('.category-section h5');
    if (categories.length === 0) {
        alert('لا توجد فئات متوفرة');
        return;
    }
    
    let categoryList = 'اختر الفئة للانتقال إليها:\n\n';
    categories.forEach((cat, index) => {
        const categoryName = cat.textContent.replace('📂 ', '').split(' (')[0];
        categoryList += `${index + 1}. ${categoryName}\n`;
    });
    
    const choice = prompt(categoryList + '\nأدخل رقم الفئة:');
    const choiceNum = parseInt(choice);
    
    if (choiceNum && choiceNum > 0 && choiceNum <= categories.length) {
        categories[choiceNum - 1].scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
};
