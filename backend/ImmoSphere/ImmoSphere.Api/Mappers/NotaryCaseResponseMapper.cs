using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Api.Mappers;

public static class NotaryCaseResponseMapper
{
    public static object Clients(IReadOnlyList<NotaryCase> cases, int pendingRequests) => new
    {
        counts = new { associatedClients = cases.Select(c => c.Client.Id).Distinct().Count(), accessibleCases = cases.Count, pendingRequests },
        clients = cases.GroupBy(c => c.Client.Id).Select(g => Client(g.ToList()))
    };

    private static object Client(IReadOnlyList<NotaryCase> cases)
    {
        var c = cases[0].Client;
        return new { c.Id, c.FirstName, c.LastName, c.AvatarUrl, c.Email, c.Phone,
            city = (string?)null, associatedAt = (DateTime?)null, associatedCaseCount = cases.Count };
    }

    public static object ClientDetail(IReadOnlyList<NotaryCase> cases)
    {
        var c = cases[0].Client;
        return new { c.Id, c.FirstName, c.LastName, c.AvatarUrl, c.Email, c.Phone,
            city = (string?)null, associatedAt = (DateTime?)null, associatedCaseCount = cases.Count,
            officialAddress = (string?)null, roleLabel = (string?)null, description = (string?)null,
            currentCaseId = cases[0].Id,
            cases = cases.Select(r => new {
                r.Id, r.Reference, client = r.Client, property = new {
                    id = r.Property.Id.ToString(), r.Property.Title, city = r.Property.City ?? "", r.Property.PostalCode,
                    locationLabel = r.Property.Address, r.Property.Address, r.Property.ImageUrl, r.Property.Price,
                    r.Property.Peb, r.Property.LivingArea, r.Property.Bedrooms, r.Property.TerraceArea,
                    cadastralIncome = (decimal?)null, r.Property.Floor, r.Property.TotalFloors,
                    agency = r.Agency is null ? null : new { r.Agency.Id, r.Agency.Name, r.Agency.LogoUrl,
                        r.Agency.AgentName, r.Agency.IpiNumber, r.Agency.Phone }
                }, associationStatus = "accepted", documentCount = r.Documents.Count, r.TransactionType,
                receivedAt = r.SubmittedAt, validatedAt = (DateTime?)null,
                documents = r.Documents.Select(Document), archiveSizeInBytes = (long?)null
            })
        };
    }

    public static object Cases(IReadOnlyList<NotaryCase> cases) => new
    {
        counts = new { accessibleCases = cases.Count, associatedClients = cases.Select(c => c.Client.Id).Distinct().Count(),
            availableDocuments = cases.Sum(c => c.Documents.Count) },
        cases = cases.Select(r => new { r.Id, r.Reference,
            client = new { r.Client.Id, r.Client.FirstName, r.Client.LastName, r.Client.AvatarUrl },
            property = new { r.Property.Title, r.Property.City, r.Property.PostalCode, locationLabel = r.Property.Address },
            associationStatus = "accepted", r.TransactionType, documentCount = r.Documents.Count, validatedAt = (DateTime?)null })
    };

    private static object Document(NotaryCaseDocument d) => new
    {
        d.Id, d.Name, d.Category, d.MimeType, d.SizeInBytes, description = (string?)null, addedAt = (DateTime?)null
    };

    public static object Detail(NotaryCase r)
    {
        var p = r.Property;
        var c = r.Client;
        var owner = r.Owner;
        var agency = r.Agency;
        return new {
            r.Id, r.Reference, client = new { c.Id, c.FirstName, c.LastName, c.AvatarUrl },
            associationStatus = "accepted", r.TransactionType, documentCount = r.Documents.Count,
            validatedAt = (DateTime?)null, expectedAgreementDate = (DateTime?)null,
            partyCount = 1 + (owner is null ? 0 : 1) + (agency is null ? 0 : 1),
            property = new { id = p.Id.ToString(), p.Title, p.City, p.PostalCode, locationLabel = p.Address,
                p.Address, p.ImageUrl, p.Price, p.Peb, p.Floor },
            information = new {
                property = new { propertyTypeLabel = p.Type, actNatureLabel = p.Transaction,
                    agreedPrice = (decimal?)null, p.LivingArea, p.Bedrooms, p.Bathrooms, p.Toilets, p.TotalFloors,
                    p.TerraceArea, p.ConstructionYear, availabilityLabel = p.Availability,
                    parkingLabel = p.Parking == true || p.Garage == true ? "Oui" : p.Parking == false && p.Garage == false ? "Non" : null,
                    conditionLabel = p.Condition, p.Description, p.Equipment, p.SecondaryImageUrl,
                    secondaryImageCaption = (string?)null, p.PublicListingId },
                legal = new { internalReference = r.Reference, openedAt = (DateTime?)null,
                    actingNotary = new { r.Notary.Name, r.Notary.AvatarUrl },
                    partnerAgency = agency is null ? null : new { agency.Name, agency.AgentName },
                    status = (object?)null, progress = (object?)null }
            },
            parties = new {
                client = new { c.Name, c.AvatarUrl, c.Email, c.Phone, clientId = c.Id,
                    civilStatusLabel = (string?)null, legalAddress = (string?)null, legalLanguageLabel = (string?)null,
                    nationalRegisterVerified = (bool?)null, isPrincipalBuyer = (bool?)null, isMandant = (bool?)null },
                owner = owner is null ? null : new { owner.Name, owner.AvatarUrl, owner.Email, owner.Phone,
                    ownershipLabel = (string?)null, representedByNotary = (bool?)null, isSeller = (bool?)null,
                    isTransferringParty = (bool?)null, notaryName = (string?)null, notaryOfficeLabel = (string?)null, coordinationLabel = (string?)null },
                agency = agency is null ? null : new { agency.Name, avatarUrl = agency.LogoUrl, agency.Email, agency.Phone,
                    publicAgencyId = agency.Id, agency.AgentName, agency.IpiNumber, ipiVerified = (bool?)null,
                    mandateLabel = (string?)null, exclusiveMandate = (bool?)null, officeAddress = agency.Address }
            },
            documents = r.Documents.Select(Document)
        };
    }
}
