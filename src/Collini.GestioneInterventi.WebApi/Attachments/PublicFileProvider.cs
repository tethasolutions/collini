using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Collini.GestioneInterventi.WebApi.Attachments;

/// <summary>
/// File statici pubblici: tutto wwwroot tranne gli allegati, che passano dal controller e richiedono il login.
/// Il controllo è sul nome del file e non sull'indirizzo, che su Windows si può scrivere in molti modi.
/// </summary>
public class PublicFileProvider : IFileProvider
{
    private readonly IFileProvider files;
    private readonly string attachmentsPath;

    public PublicFileProvider(IFileProvider files, string attachmentsPath)
    {
        this.files = files;
        this.attachmentsPath = Path.GetFullPath(attachmentsPath);
    }

    public IFileInfo GetFileInfo(string subpath)
    {
        var file = files.GetFileInfo(subpath);

        return file.Exists && File.Exists(Path.Combine(attachmentsPath, file.Name))
            ? new NotFoundFileInfo(file.Name)
            : file;
    }

    public IDirectoryContents GetDirectoryContents(string subpath) => files.GetDirectoryContents(subpath);

    public IChangeToken Watch(string filter) => files.Watch(filter);
}
