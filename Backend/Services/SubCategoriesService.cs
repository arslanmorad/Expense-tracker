

using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class SubCategoriesService(AppDbContext _context, UserManager<ApplicationUser> _userManager) : ISubCategoriesService
{
    public async Task<ServiceResult<CreateSubCategoryResponse>> CreateAsync(CreateSubCategoryRequest request, ClaimsPrincipal claimsPrincipal)
    {
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return ServiceResult<CreateSubCategoryResponse>.Fail("User not found");
        }

        if (request.Name.Length > 25)
        {
            return ServiceResult<CreateSubCategoryResponse>.Fail("Name must be fewer than 25 characters");
        }

        if (request.Icon.Length > 5)
        {
            return ServiceResult<CreateSubCategoryResponse>.Fail("Icon must be fewer than 5 characters");
        }

        var subCategory = new SubCategory
        {
            UserId = user.Id,
            CategoryId = request.CategoryId,
            Name = request.Name,
            Icon = request.Icon,
            CreatedAt = DateTime.UtcNow
        };

        _context.SubCategories.Add(subCategory);

        var auditLog = new AuditLog
        {
            EntityType = "SubCategories",
            EntityId = subCategory.Id,
            UserId = user.Id,
            Action = "Created",
            OldValue = "N/A",
            NewValue = $"Name: {subCategory.Name}, Icon: {subCategory.Icon}",
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        var response = new CreateSubCategoryResponse(
            Id: subCategory.Id,
            CategoryId: subCategory.CategoryId,
            Name: subCategory.Name,
            Icon: subCategory.Icon,
            CreatedAt: subCategory.CreatedAt
        );

        return ServiceResult<CreateSubCategoryResponse>.Ok(response);
    }

    public async Task<ServiceResult<UpdateSubCategoryResponse>> UpdateAsync(int subCategoryId, UpdateSubCategoryRequest request, ClaimsPrincipal claimsPrincipal)
    {
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return ServiceResult<UpdateSubCategoryResponse>.Fail("User not found");
        }

        var subCategory = await _context.SubCategories.FirstOrDefaultAsync(c => c.Id == subCategoryId && !c.IsDeleted);
        if (subCategory is null)
        {
            return ServiceResult<UpdateSubCategoryResponse>.Fail("Category not found");
        }

        if (subCategory.UserId != user.Id)
        {
            return ServiceResult<UpdateSubCategoryResponse>.Fail("You do not own this category");
        }

        if (request.Name.Length > 25)
        {
            return ServiceResult<UpdateSubCategoryResponse>.Fail("Name must be fewer than 25 characters");
        }

        if (request.Icon.Length > 5)
        {
            return ServiceResult<UpdateSubCategoryResponse>.Fail("Icon must be fewer than 5 characters");
        }

        var oldName = subCategory.Name;
        var oldIcon = subCategory.Icon;

        subCategory.Name = request.Name;
        subCategory.Icon = request.Icon;

        var auditLog = new AuditLog
        {
            EntityType = "SubCategories",
            EntityId = subCategory.Id,
            UserId = user.Id,
            Action = "Updated",
            OldValue = $"Name {oldName}, Icon: {oldIcon}",
            NewValue = $"Name {subCategory.Name}, Icon: {subCategory.Icon}",
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        var response = new UpdateSubCategoryResponse(
            Id: subCategory.Id,
            Name: subCategory.Name,
            Icon: subCategory.Icon,
            CreatedAt: subCategory.CreatedAt
        );

        return ServiceResult<UpdateSubCategoryResponse>.Ok(response);    
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int subCategoryId, ClaimsPrincipal claimsPrincipal)
    {
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return ServiceResult<bool>.Fail("User not found");
        }

        var subCategory = await _context.SubCategories.FirstOrDefaultAsync(sc => sc.Id == subCategoryId && !sc.IsDeleted);
        if (subCategory is null)
        {
            return ServiceResult<bool>.Fail("Category not found");
        }

        if (subCategory.UserId != user.Id)
        {
            return ServiceResult<bool>.Fail("You do not own this category");
        }

        subCategory.IsDeleted = true;

        var auditLog = new AuditLog
        {
            EntityType = "Categories",
            EntityId = subCategory.Id,
            UserId = user.Id,
            Action = "Deleted",
            OldValue = $"Name {subCategory.Name}, Icon: {subCategory.Icon}",
            NewValue = "N/A",
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        return ServiceResult<bool>.Ok(true);     
    }
}