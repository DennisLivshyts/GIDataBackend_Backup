using GIDataBackend.DTOs;
using GIDataBackend.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/account-requests")]
public class AccountRequestsController : ControllerBase
{
    private readonly IAccountRequestService _svc;
    private readonly ILogger<AccountRequestsController> _logger;

    public AccountRequestsController(IAccountRequestService svc, ILogger<AccountRequestsController> logger)
    {
        _svc = svc;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AccountRequestDto dto)
    {
        if (dto == null) return BadRequest(new { message = "Missing payload" });
        if (string.IsNullOrWhiteSpace(dto.NetworkLogin) || string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName) || string.IsNullOrWhiteSpace(dto.Email))
        {
            return BadRequest(new { message = "Missing required fields" });
        }

        try
        {
            await _svc.SendRequestAsync(dto);
            // 202 Accepted - request queued/sent
            return Accepted(new { message = "Request submitted" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing account request");
            return StatusCode(500, new { message = "Failed to process request" });
        }
    }
}
