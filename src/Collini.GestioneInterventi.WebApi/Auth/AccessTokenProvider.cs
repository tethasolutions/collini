using Collini.GestioneInterventi.Application.Session;

namespace Collini.GestioneInterventi.WebApi.Auth;

public class AccessTokenProvider : IAccessTokenProvider
{
    private const string AuthorizationHeaderKey = "Authorization";
    private const string AuthorizationQueryStringKey = "access_token";
    private const string AuthorizationType = "Bearer";
    private const string AuthorizationCookieKey = "collini_token";

    private readonly IHttpContextAccessor httpContextAccessor;

    private string? accessToken;
    public string? AccessToken => accessToken ??=
        GetAccessTokenFromHeader() ?? GetAccessTokenFromQueryString() ?? GetAccessTokenFromCookie();

    public AccessTokenProvider(IHttpContextAccessor httpContextAccessor)
    {
        this.httpContextAccessor = httpContextAccessor;
    }

    private string? GetAccessTokenFromHeader()
    {
        var headers = httpContextAccessor.HttpContext?.Request.Headers;

        if (headers == null || !headers.ContainsKey(AuthorizationHeaderKey))
        {
            return null;
        }

        var header = headers[AuthorizationHeaderKey];

        if (header.Count != 1)
        {
            return null;
        }

        var value = header[0];

        if (value == null || !value.StartsWith($"{AuthorizationType} "))
        {
            return null;
        }

        return value[(AuthorizationType.Length + 1)..];
    }

    /// <summary>
    /// Un link aperto dal browser non manda intestazioni: per i soli allegati vale anche il cookie.
    /// Per tutto il resto no, altrimenti un altro sito potrebbe far eseguire operazioni all'utente.
    /// </summary>
    private string? GetAccessTokenFromCookie()
    {
        var request = httpContextAccessor.HttpContext?.Request;

        if (request == null || !HttpMethods.IsGet(request.Method))
        {
            return null;
        }

        var isAttachment = request.Path.StartsWithSegments("/attachments") ||
                           request.Path.Value?.Contains("-attachment/download-file/", StringComparison.OrdinalIgnoreCase) == true;

        return isAttachment ? request.Cookies[AuthorizationCookieKey] : null;
    }

    private string? GetAccessTokenFromQueryString()
    {
        var query = httpContextAccessor.HttpContext?.Request.Query;

        if (query == null || !query.ContainsKey(AuthorizationQueryStringKey))
        {
            return null;
        }

        var values = query[AuthorizationQueryStringKey];

        if (values.Count != 1)
        {
            return null;
        }

        var value = values.Single();

        return value;
    }
}