namespace Collini.GestioneInterventi.Domain.Docs;

public enum ActivityStatus
{
    Planned,
    CompletedSuccessfully,
    CompletedUnsuccessfully,
    Canceled,
    ToComplete,
    CompletedQuotation,
    MaterialReady
}

public static class ActivityStatusExtensions
{
    /// <summary>
    /// Stati per cui sono ammesse le e-mail automatiche di pianificazione agli operatori.
    /// Whitelist: ogni altro stato (completati, annullato, da terminare...) non notifica mai.
    /// </summary>
    public static bool IsNotifiable(this ActivityStatus status)
    {
        return status is ActivityStatus.Planned or ActivityStatus.MaterialReady;
    }
}