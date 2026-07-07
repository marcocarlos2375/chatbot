using System.Net.Http.Headers;

namespace WS.Schatbot.Client.Web.Services;

public class AuthorizedHttpClient
{
    private readonly IHttpClientFactory _factory;
    private readonly AuthService _auth;

    public AuthorizedHttpClient(IHttpClientFactory factory, AuthService auth)
    {
        _factory = factory;
        _auth = auth;
    }

    public HttpClient Create()
    {
        var client = _factory.CreateClient("SchatbotApi");
        var token = _auth.GetToken();
        if (!string.IsNullOrEmpty(token))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Send the UI language so the backend can localize error messages / emails.
        client.DefaultRequestHeaders.AcceptLanguage.Clear();
        client.DefaultRequestHeaders.AcceptLanguage.Add(new StringWithQualityHeaderValue(_auth.CurrentLanguage));
        return client;
    }
}
