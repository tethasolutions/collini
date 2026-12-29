namespace Collini.GestioneInterventi.Framework.Configuration;

public interface IColliniConfiguration
{
    bool AllowCors { get; }
    string? CorsOrigins { get; }
    string? AttachmentsPath { get; }
    /// <summary>Ore di inattività dopo le quali bisogna rifare il login.</summary>
    int SessionIdleHours { get; }
}