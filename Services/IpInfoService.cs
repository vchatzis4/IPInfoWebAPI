using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using IPInfoWebAPI.Interfaces;
using IPInfoWebAPI.Models;

namespace IPInfoWebAPI.Services;

public class IpInfoService : IIpInfoService
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly ILogger<IpInfoService> _logger;
    private readonly IConfiguration _configuration;
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(10);

    public IpInfoService(
        HttpClient httpClient,
        IMemoryCache cache,
        ILogger<IpInfoService> logger,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<IpInfo?> GetIpInfoAsync(string ipAddress)
    {
        try
        {
            if (!await IsValidIpAddressAsync(ipAddress))
            {
                _logger.LogWarning("Invalid IP address: {IpAddress}", ipAddress);
                return null;
            }

            var cacheKey = $"ipinfo_{ipAddress}";
            
            if (_cache.TryGetValue<IpInfo>(cacheKey, out var cachedInfo))
            {
                _logger.LogInformation("Returning cached IP info for {IpAddress}", ipAddress);
                return cachedInfo;
            }

            var ipInfo = await FetchIpInfoFromApiAsync(ipAddress);
            
            if (ipInfo != null)
            {
                _cache.Set(cacheKey, ipInfo, _cacheExpiration);
                _logger.LogInformation("IP info cached for {IpAddress}", ipAddress);
            }

            return ipInfo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting IP info for {IpAddress}", ipAddress);
            return null;
        }
    }

    public async Task<IpInfo?> GetCurrentClientIpInfoAsync(string clientIp)
    {
        return await GetIpInfoAsync(clientIp);
    }

    public Task<bool> IsValidIpAddressAsync(string ipAddress)
    {
        return Task.FromResult(IPAddress.TryParse(ipAddress, out _));
    }

    public async Task<List<IpInfo>> GetBulkIpInfoAsync(List<string> ipAddresses)
    {
        var tasks = ipAddresses
            .Distinct()
            .Select(ip => GetIpInfoAsync(ip))
            .ToList();

        var results = await Task.WhenAll(tasks);
        
        return results
            .Where(info => info != null)
            .Select(info => info!)
            .ToList();
    }

    private async Task<IpInfo?> FetchIpInfoFromApiAsync(string ipAddress)
    {
        try
        {
            var apiToken = _configuration["IpInfo:ApiToken"];
            var apiUrl = string.IsNullOrEmpty(apiToken) 
                ? $"https://ipinfo.io/{ipAddress}/json"
                : $"https://ipinfo.io/{ipAddress}/json?token={apiToken}";

            var response = await _httpClient.GetAsync(apiUrl);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to fetch IP info. Status: {StatusCode}", response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<IpInfoApiResponse>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (apiResponse == null)
                return null;

            return new IpInfo
            {
                Ip = apiResponse.Ip ?? ipAddress,
                Hostname = apiResponse.Hostname,
                City = apiResponse.City,
                Region = apiResponse.Region,
                Country = apiResponse.Country,
                Location = apiResponse.Loc,
                Organization = apiResponse.Org,
                Postal = apiResponse.Postal,
                Timezone = apiResponse.Timezone,
                RequestedAt = DateTime.UtcNow
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while fetching IP info for {IpAddress}", ipAddress);
            return null;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Request timeout while fetching IP info for {IpAddress}", ipAddress);
            return null;
        }
    }

    private class IpInfoApiResponse
    {
        public string? Ip { get; set; }
        public string? Hostname { get; set; }
        public string? City { get; set; }
        public string? Region { get; set; }
        public string? Country { get; set; }
        public string? Loc { get; set; }
        public string? Org { get; set; }
        public string? Postal { get; set; }
        public string? Timezone { get; set; }
    }
}