namespace ImmoSphere.Api.Dtos.Notaries;

public class NotaryVerificationDecisionDto
{
    public Guid RequestId { get; set; }
    public bool Approved { get; set; }
    public bool DirectoryChecked { get; set; }
    public bool IdentityChecked { get; set; }
}
