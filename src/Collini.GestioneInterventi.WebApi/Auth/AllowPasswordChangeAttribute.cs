namespace Collini.GestioneInterventi.WebApi.Auth;

/// <summary>Azione permessa anche a chi deve ancora cambiare la password.</summary>
[AttributeUsage(AttributeTargets.Method)]
public class AllowPasswordChangeAttribute : Attribute
{
}
