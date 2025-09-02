namespace IPInfoWebAPI.Models;

public class IpInfo
{
    public string Ip { get; set; } = string.Empty;
    public string? Hostname { get; set; }
    public string? City { get; set; }
    public string? Region { get; set; }
    public string? Country { get; set; }
    public string? Location { get; set; }
    public string? Organization { get; set; }
    public string? Postal { get; set; }
    public string? Timezone { get; set; }
    public bool? IsVpn { get; set; }
    public bool? IsProxy { get; set; }
    public bool? IsTor { get; set; }
    public DateTime RequestedAt { get; set; }
}