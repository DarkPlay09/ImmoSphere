namespace ImmoSphere.Domain.Exceptions;

public sealed class TauxHypothecaireIndisponibleException
    : Exception
{
    public TauxHypothecaireIndisponibleException(
        Exception? innerException = null)
        : base(
            "Aucun taux hypothécaire de référence n'est actuellement disponible.",
            innerException)
    {
    }
}