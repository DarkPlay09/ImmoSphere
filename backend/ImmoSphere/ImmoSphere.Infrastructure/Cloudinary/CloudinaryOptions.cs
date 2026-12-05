namespace ImmoSphere.Infrastructure.Cloudinary;

public sealed class CloudinaryOptions
{
    public string CloudName { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;
    public string EditModel { get; set; } = "flux-2-flash-edit";
}
