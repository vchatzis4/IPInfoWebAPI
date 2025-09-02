using Microsoft.AspNetCore.Mvc;
using IPInfoWebAPI.Interfaces;
using IPInfoWebAPI.Models;

namespace IPInfoWebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class IpInfoController : ControllerBase
{
    private readonly IIpInfoService _ipInfoService;
    private readonly ILogger<IpInfoController> _logger;

    public IpInfoController(IIpInfoService ipInfoService, ILogger<IpInfoController> logger)
    {
        _ipInfoService = ipInfoService;
        _logger = logger;
    }

    [HttpGet("lookup/{ipAddress}")]
    [ProducesResponseType(typeof(ApiResponse<IpInfo>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetIpInfo(string ipAddress)
    {
        _logger.LogInformation("IP lookup requested for: {IpAddress}", ipAddress);

        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "IP address is required",
                Errors = new List<string> { "IP address cannot be empty" }
            });
        }

        if (!await _ipInfoService.IsValidIpAddressAsync(ipAddress))
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Invalid IP address format",
                Errors = new List<string> { $"'{ipAddress}' is not a valid IP address" }
            });
        }

        var ipInfo = await _ipInfoService.GetIpInfoAsync(ipAddress);

        if (ipInfo == null)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Message = "IP information not found",
                Errors = new List<string> { $"Could not retrieve information for IP: {ipAddress}" }
            });
        }

        return Ok(new ApiResponse<IpInfo>
        {
            Success = true,
            Data = ipInfo,
            Message = "IP information retrieved successfully"
        });
    }

    [HttpGet("current")]
    [ProducesResponseType(typeof(ApiResponse<IpInfo>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetCurrentIpInfo()
    {
        var clientIp = GetClientIpAddress();
        _logger.LogInformation("Current IP lookup requested. Client IP: {ClientIp}", clientIp);

        if (string.IsNullOrEmpty(clientIp))
        {
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Could not determine client IP address",
                Errors = new List<string> { "Unable to extract client IP from request" }
            });
        }

        var ipInfo = await _ipInfoService.GetCurrentClientIpInfoAsync(clientIp);

        if (ipInfo == null)
        {
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Failed to retrieve IP information",
                Errors = new List<string> { "An error occurred while fetching IP information" }
            });
        }

        return Ok(new ApiResponse<IpInfo>
        {
            Success = true,
            Data = ipInfo,
            Message = "Current IP information retrieved successfully"
        });
    }

    [HttpPost("bulk")]
    [ProducesResponseType(typeof(ApiResponse<List<IpInfo>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBulkIpInfo([FromBody] List<string> ipAddresses)
    {
        if (ipAddresses == null || !ipAddresses.Any())
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "No IP addresses provided",
                Errors = new List<string> { "Please provide at least one IP address" }
            });
        }

        if (ipAddresses.Count > 100)
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Too many IP addresses",
                Errors = new List<string> { "Maximum 100 IP addresses allowed per request" }
            });
        }

        _logger.LogInformation("Bulk IP lookup requested for {Count} addresses", ipAddresses.Count);

        var results = await _ipInfoService.GetBulkIpInfoAsync(ipAddresses);

        return Ok(new ApiResponse<List<IpInfo>>
        {
            Success = true,
            Data = results,
            Message = $"Retrieved information for {results.Count} out of {ipAddresses.Count} IP addresses"
        });
    }

    [HttpPost("validate")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ValidateIpAddress([FromBody] IpInfoRequest request)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return Ok(new ApiResponse<bool>
            {
                Success = false,
                Data = false,
                Message = "Invalid IP address",
                Errors = errors
            });
        }

        var isValid = await _ipInfoService.IsValidIpAddressAsync(request.IpAddress);

        return Ok(new ApiResponse<bool>
        {
            Success = true,
            Data = isValid,
            Message = isValid ? "Valid IP address" : "Invalid IP address"
        });
    }

    private string GetClientIpAddress()
    {
        var forwardedFor = Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            var ips = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (ips.Length > 0)
            {
                return ips[0].Trim();
            }
        }

        var remoteIp = HttpContext.Connection.RemoteIpAddress;
        if (remoteIp != null)
        {
            if (remoteIp.IsIPv4MappedToIPv6)
            {
                remoteIp = remoteIp.MapToIPv4();
            }
            return remoteIp.ToString();
        }

        return string.Empty;
    }
}