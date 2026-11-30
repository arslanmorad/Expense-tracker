
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;


[ApiController]
[Route("api/currency")]
[Authorize]
public class CurrencyController(ICurrencyService _ICurrencyService, UserManager<ApplicationUser> _userManager) : ControllerBase
{

    [HttpPut("changeCurrency")]
    public async Task<ActionResult> ChangeCurrencyAsync(ChangeCurrencyRequest request)
    {
        var user  = await _userManager.GetUserAsync(User);
        if (user is null)
        {
           return Unauthorized("User not found");
        }

        var result = await _ICurrencyService.ChangeAsync(user.Id, request.FromCurrency, request.ToCurrency);
        if (!result.Success)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }
}