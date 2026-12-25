namespace ImmoSphere.Domain.Exceptions;

public sealed class PaiementEnAttenteException(Uri url) : Exception
{
    public Uri Url { get; } = url;
}

public sealed class CheckoutIndisponibleException(Exception cause)
    : Exception("Stripe est temporairement indisponible.", cause);

public sealed class CheckoutConcurrentException()
    : Exception("Un autre paiement est déjà en attente pour ce compte.");
