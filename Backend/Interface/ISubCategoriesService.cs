

using System.Security.Claims;

public interface ISubCategoriesService
{
    Task<ServiceResult<CreateSubCategoryResponse>> CreateAsync(CreateSubCategoryRequest request, ClaimsPrincipal claimsPrincipal);
    Task<ServiceResult<UpdateSubCategoryResponse>> UpdateAsync(int subCategoryId, UpdateSubCategoryRequest request, ClaimsPrincipal claimsPrincipal);
    Task<ServiceResult<bool>> DeleteAsync(int subCategoryId, ClaimsPrincipal claimsPrincipal);
}