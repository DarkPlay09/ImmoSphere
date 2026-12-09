namespace ImmoSphere.Domain.Core.Notaries;

public record NotaryAssociationRequests(
    NotaryAssociationRequestCounts Counts,
    IReadOnlyList<NotaryAssociationRequestSummary> Requests);

public record NotaryAssociationRequestCounts(int Pending, int Accepted, int Refused);
