using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


[ApiController]
[Route("api/subCategories")]
[Authorize]
public class SubCategoriesController(ISubCategoriesService _service) : ControllerBase
{
    [HttpPost("createSubCategory")]
    public async Task<ActionResult> CreateSubCategoryAsync(CreateSubCategoryRequest request)
    {
        var response = await _service.CreateAsync(request, User);
        if (!response.Success)
        {
            return BadRequest(response.ErrorMessage);
        }

        return Ok(response.Data);   
    }

    [HttpPut("updateSubCategory/{subCategoryId}")]
    public async Task<ActionResult> UpdateSubCategoryAsync(UpdateSubCategoryRequest request, int subCategoryId)
    {
        var response = await _service.UpdateAsync(subCategoryId, request, User);
        if (!response.Success)
        {
            return BadRequest(response.ErrorMessage);
        }

        return Ok(response.Data);     
    }

    [HttpDelete("deleteSubCategory/{subCategoryId}")]
    public async Task<ActionResult> DeleteSubCategoryAsync(int subCategoryId)
    {
        var response = await _service.DeleteAsync(subCategoryId, User);
        if (!response.Success)
        {
            return BadRequest(response.ErrorMessage);
        }

        return Ok(response.Data);  
    }
}