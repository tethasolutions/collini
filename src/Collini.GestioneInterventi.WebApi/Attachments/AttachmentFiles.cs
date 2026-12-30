using Collini.GestioneInterventi.Framework.Configuration;
using Collini.GestioneInterventi.Framework.Exceptions;

namespace Collini.GestioneInterventi.WebApi.Attachments;

public static class AttachmentFiles
{
    /// <summary>Percorso di un allegato. Vale solo il nome del file: niente cartelle, quindi niente uscite.</summary>
    public static string Resolve(IColliniConfiguration configuration, string fileName)
    {
        var path = Path.Combine(Path.GetFullPath(configuration.AttachmentsPath!), Path.GetFileName(fileName));

        if (!File.Exists(path))
        {
            throw new NotFoundException("Allegato non trovato.");
        }

        return path;
    }
}
