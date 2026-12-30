using Collini.GestioneInterventi.Framework.Configuration;
using Collini.GestioneInterventi.WebApi.Attachments;
using Collini.GestioneInterventi.WebApi.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;

namespace Collini.GestioneInterventi.WebApi.Controllers;

[RequireUser]
public class AttachmentsController : ControllerBase
{
    /// <summary>Tipi che il browser può mostrare senza eseguire nulla; gli altri si scaricano.</summary>
    private static readonly string[] Inline =
        { "application/pdf", "image/jpeg", "image/png", "image/gif", "image/bmp", "image/webp", "text/plain" };

    private readonly IColliniConfiguration configuration;

    public AttachmentsController(IColliniConfiguration configuration)
    {
        this.configuration = configuration;
    }

    // stesso indirizzo di quando erano file statici: i link esistenti restano validi
    [HttpGet("/attachments/{fileName}")]
    public IActionResult Get(string fileName)
    {
        var path = AttachmentFiles.Resolve(configuration, fileName);

        if (!new FileExtensionContentTypeProvider().TryGetContentType(path, out var contentType))
        {
            contentType = "application/octet-stream";
        }

        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private";

        return Inline.Contains(contentType)
            ? PhysicalFile(path, contentType, enableRangeProcessing: true)
            : PhysicalFile(path, contentType, Path.GetFileName(path));
    }
}
