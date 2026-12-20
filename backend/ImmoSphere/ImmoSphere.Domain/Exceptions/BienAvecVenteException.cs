namespace ImmoSphere.Domain.Exceptions;

public sealed class BienAvecVenteException()
    : Exception("Cette annonce est liée à une vente enregistrée.");
