namespace ImmoSphere.Api.Dtos.Profile;

/// <summary>Changement de mot de passe depuis le profil (<c>POST /api/profile/password</c>).</summary>
public sealed class ChangePasswordRequestDto
{
    public string? CurrentPassword { get; init; }
    public string? NewPassword { get; init; }
}
