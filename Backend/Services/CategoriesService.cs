


using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyApiProject.Migrations;

public class CategoriesService(AppDbContext _context, UserManager<ApplicationUser> _userManager) : ICategoriesService
{
    public async Task<ServiceResult<CreateCategoryResponse>> CreateAsync(CreateCategoryRequest request, ClaimsPrincipal claimsPrincipal)
    {
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return ServiceResult<CreateCategoryResponse>.Fail("User not found");
        }

        if (request.Name.Length > 25)
        {
            return ServiceResult<CreateCategoryResponse>.Fail("Name must be fewer than 25 characters");
        }

        if (request.Icon.Length > 5)
        {
            return ServiceResult<CreateCategoryResponse>.Fail("Icon must be fewer than 5 characters");
        }

        var category = new Category
        {
            UserId = user.Id,
            Name = request.Name,
            Type = request.Type,
            Icon = request.Icon,
            CreatedAt = DateTime.UtcNow         
        };

        _context.Categories.Add(category);

        var auditLog = new AuditLog
        {
            EntityType = "Categories",
            EntityId = category.Id,
            UserId = user.Id,
            Action = "Created",
            OldValue = "N/A",
            NewValue = $"Name: {category.Name}, Type: {category.Type} Icon: {category.Icon}",
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);


        await _context.SaveChangesAsync();  

        var response = new CreateCategoryResponse(
            Id: category.Id,
            Name: category.Name,
            Type: category.Type,
            Icon: category.Icon,
            CreatedAt: category.CreatedAt
        );      

        return ServiceResult<CreateCategoryResponse>.Ok(response);
    
    }

    public async Task<ServiceResult<List<Category>>> GetAllIncomeAsync(ClaimsPrincipal claimsPrincipal)
    { 
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return  ServiceResult<List<Category>>.Fail("User not found");
        }

        var categories = await _context.Categories
        .Where(c => c.UserId == user.Id && c.Type == "Income" && !c.IsDeleted)
        .Include(b => b.Budgets!.Where(b => !b.IsDeleted))
        .Include (sb => sb.SubCategory!.Where(sb => !sb.IsDeleted))
        .ToListAsync();

        if (categories is null)
        {
            return ServiceResult<List<Category>>.Fail("No categories found");
        }

        return ServiceResult<List<Category>>.Ok(categories);   
    }
    public async Task<ServiceResult<List<Category>>> GetAllExpenseAsync(ClaimsPrincipal claimsPrincipal)
    { 
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return  ServiceResult<List<Category>>.Fail("User not found");
        }

        var categories = await _context.Categories
        .Where(c => c.UserId == user.Id && c.Type == "Expense" && !c.IsDeleted)
        .Include(c => c.Budgets!.Where(b => !b.IsDeleted && b.SubCategoryId == null))
        .Include(c => c.SubCategory!.Where(sb => !sb.IsDeleted))
            .ThenInclude(sb => sb.Budgets!.Where(b => !b.IsDeleted))
        .ToListAsync();

        if (categories is null)
        {
            return ServiceResult<List<Category>>.Fail("No categories found");
        }

        return ServiceResult<List<Category>>.Ok(categories);
    }
        
    
    public async Task<ServiceResult<bool>> DeleteAsync(int categoryId, ClaimsPrincipal claimsPrincipal)
    {
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return ServiceResult<bool>.Fail("User not found");
        }

        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == categoryId && !c.IsDeleted);
        if (category is null)
        {
            return ServiceResult<bool>.Fail("Category not found");
        }

        if (category.UserId != user.Id)
        {
            return ServiceResult<bool>.Fail("You do not own this category");
        }

        category.IsDeleted = true;

        var budgets = await _context.Budgets.Where(b => b.CategoryId == categoryId && !b.IsDeleted).ToListAsync();
        foreach (var budget in budgets)
        {
            budget.IsDeleted = true;
        }

        var auditLog = new AuditLog
        {
            EntityType = "Categories",
            EntityId = category.Id,
            UserId = user.Id,
            Action = "Deleted",
            OldValue = $"Name {category.Name}, Type: {category.Type} Icon: {category.Icon}",
            NewValue = "N/A",
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        return ServiceResult<bool>.Ok(true);
       
    }
    public async Task<ServiceResult<UpdateCategoryResponse>> UpdateAsync(int categoryId, UpdateCategoryRequest request, ClaimsPrincipal claimsPrincipal)
    { 
       var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return ServiceResult<UpdateCategoryResponse>.Fail("User not found");
        }

        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == categoryId && !c.IsDeleted);
        if (category is null)
        {
            return ServiceResult<UpdateCategoryResponse>.Fail("Category not found");
        }

        if (category.UserId != user.Id)
        {
            return ServiceResult<UpdateCategoryResponse>.Fail("You do not own this category");
        }

         if (request.Name.Length > 25)
        {
            return ServiceResult<UpdateCategoryResponse>.Fail("Name must be fewer than 25 characters");
        }

        if (request.Icon.Length > 5)
        {
            return ServiceResult<UpdateCategoryResponse>.Fail("Icon must be fewer than 5 characters");
        }

        var oldName = category.Name;
        var oldType = category.Type;
        var oldIcon = category.Icon;

        category.Name = request.Name;
        category.Type = request.Type;
        category.Icon = request.Icon;

        var auditLog = new AuditLog
        {
            EntityType = "Categories",
            EntityId = category.Id,
            UserId = user.Id,
            Action = "Updated",
            OldValue = $"Name {oldName}, Type: {oldType} Icon: {oldIcon}",
            NewValue = $"Name {category.Name}, Type: {category.Type} Icon: {category.Icon}",
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        var response = new UpdateCategoryResponse(
            Id: category.Id,
            Name: category.Name,
            Type: category.Type,
            Icon: category.Icon
        );

        return ServiceResult<UpdateCategoryResponse>.Ok(response);
    }
}