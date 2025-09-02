using IPInfoWebAPI.Models;

namespace IPInfoWebAPI.Interfaces;

public interface IIpInfoService
{
    Task<IpInfo?> GetIpInfoAsync(string ipAddress);
    Task<IpInfo?> GetCurrentClientIpInfoAsync(string clientIp);
    Task<bool> IsValidIpAddressAsync(string ipAddress);
    Task<List<IpInfo>> GetBulkIpInfoAsync(List<string> ipAddresses);
}