-- Lua validation strategy
function validateOrder(context)
    local orderData = context.Data
    local errors = {}
    local warnings = {}
    
    -- Validate amount
    local amount = orderData.amount or 0
    if amount <= 0 then
        table.insert(errors, "Amount must be greater than zero")
    end
    
    if amount > 100000 then
        table.insert(warnings, "Large order amount - may require manual review")
    end
    
    -- Validate customer email
    local email = orderData.customerEmail or ""
    if email == "" then
        table.insert(errors, "Customer email is required")
    elseif not string.match(email, "^[%w%.%-]+@[%w%.%-]+%.[%a]+$") then
        table.insert(errors, "Invalid email format")
    end
    
    -- Validate items
    local items = orderData.items or {}
    if #items == 0 then
        table.insert(errors, "Order must contain at least one item")
    end
    
    -- Check for suspicious patterns
    local now = os.date("*t")
    if now.hour >= 23 or now.hour <= 5 then
        table.insert(warnings, "Order placed during off-hours")
    end
    
    -- Prepare result
    local result = {
        isValid = #errors == 0,
        errors = errors,
        warnings = warnings,
        validationTime = os.date("%Y-%m-%d %H:%M:%S")
    }
    
    return {
        isSuccess = #errors == 0,
        message = #errors == 0 and "Validation passed" or "Validation failed",
        outputData = result
    }
end

-- Execute validation
result = validateOrder(context)