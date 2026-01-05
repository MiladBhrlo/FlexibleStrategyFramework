// JavaScript discount calculation strategy
function calculateDiscount(context) {
    var amount = context.Data.amount || 0;
    var customerType = context.Data.customerType || 'regular';
    var items = context.Data.items || [];

    var discount = 0;
    var discountReason = '';

    // Calculate based on amount
    if (amount > 1000) {
        discount += 0.1; // 10% for large orders
        discountReason += 'Large order discount (10%), ';
    }

    // Calculate based on customer type
    if (customerType === 'premium') {
        discount += 0.15; // 15% for premium customers
        discountReason += 'Premium customer discount (15%), ';
    } else if (customerType === 'vip') {
        discount += 0.25; // 25% for VIP customers
        discountReason += 'VIP customer discount (25%), ';
    }

    // Calculate based on items
    var totalItems = items.length;
    if (totalItems > 5) {
        discount += 0.05; // 5% for multiple items
        discountReason += 'Multi-item discount (5%), ';
    }

    // Cap discount at 50%
    if (discount > 0.5) {
        discount = 0.5;
        discountReason = 'Maximum discount applied (50%)';
    }

    // Remove trailing comma
    if (discountReason.endsWith(', ')) {
        discountReason = discountReason.substring(0, discountReason.length - 2);
    }

    var finalAmount = amount * (1 - discount);

    return {
        isSuccess: true,
        message: 'Discount calculated successfully',
        outputData: {
            originalAmount: amount,
            discountPercentage: discount * 100,
            discountAmount: amount * discount,
            finalAmount: finalAmount,
            discountReason: discountReason
        }
    };
}

// Execute the function
calculateDiscount(context);