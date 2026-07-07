using System.Net;
using WS.Schatbot.Service.Web.Services.Localization;

namespace WS.Schatbot.Service.Web.Services.Email;

public static class EmailTemplates
{
    public static (string Subject, string HtmlBody) Welcome(string name, string? language = null)
    {
        var safeName = WebUtility.HtmlEncode(name);
        var subject = ServerStrings.Get("email.welcome.subject", language);
        var html = Layout(language,
            ServerStrings.Get("email.welcome.title", language, safeName),
            $"""
                <p style="font-size:16px;color:#3f3f46;margin:0 0 16px;">{ServerStrings.Get("email.welcome.hi", language, safeName)}</p>
                <p style="font-size:15px;color:#52525b;margin:0 0 16px;">{ServerStrings.Get("email.welcome.body1", language)}</p>
                <p style="font-size:15px;color:#52525b;margin:0;">{ServerStrings.Get("email.welcome.body2", language)}</p>
            """);
        return (subject, html);
    }

    public static (string Subject, string HtmlBody) EmailVerification(string name, string code, string? language = null)
    {
        var safeName = WebUtility.HtmlEncode(name);
        var safeCode = WebUtility.HtmlEncode(code);
        var subject = ServerStrings.Get("email.verify.subject", language);
        var html = Layout(language, ServerStrings.Get("email.verify.title", language), $"""
            <p style="font-size:16px;color:#3f3f46;margin:0 0 16px;">{ServerStrings.Get("email.welcome.hi", language, safeName)}</p>
            <p style="font-size:15px;color:#52525b;margin:0 0 24px;">{ServerStrings.Get("email.verify.body", language)}</p>
            <div style="text-align:center;margin:0 0 24px;">
                <div style="display:inline-block;background:#18181b;border-radius:8px;padding:20px 40px;">
                    <span style="font-size:36px;font-weight:700;letter-spacing:12px;color:#ffffff;font-family:monospace;">{safeCode}</span>
                </div>
            </div>
            <p style="font-size:13px;color:#a1a1aa;margin:0;">{ServerStrings.Get("email.verify.ignore", language)}</p>
        """);
        return (subject, html);
    }

    public static (string Subject, string HtmlBody) PasswordReset(string name, string code, string? language = null)
    {
        var safeName = WebUtility.HtmlEncode(name);
        var safeCode = WebUtility.HtmlEncode(code);
        var subject = ServerStrings.Get("email.reset.subject", language);
        var html = Layout(language, ServerStrings.Get("email.reset.title", language), $"""
            <p style="font-size:16px;color:#3f3f46;margin:0 0 16px;">{ServerStrings.Get("email.welcome.hi", language, safeName)}</p>
            <p style="font-size:15px;color:#52525b;margin:0 0 24px;">{ServerStrings.Get("email.reset.body", language)}</p>
            <div style="text-align:center;margin:0 0 24px;">
                <div style="display:inline-block;background:#18181b;border-radius:8px;padding:20px 40px;">
                    <span style="font-size:36px;font-weight:700;letter-spacing:12px;color:#ffffff;font-family:monospace;">{safeCode}</span>
                </div>
            </div>
            <p style="font-size:13px;color:#a1a1aa;margin:0;">{ServerStrings.Get("email.reset.ignore", language)}</p>
        """);
        return (subject, html);
    }

    private static string Layout(string? language, string title, string bodyContent)
    {
        var lang = ServerStrings.Normalize(language);
        var safeTitle = WebUtility.HtmlEncode(title);
        return $"""
            <!DOCTYPE html>
            <html lang="{lang}">
            <head>
                <meta charset="utf-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                <title>{safeTitle}</title>
            </head>
            <body style="margin:0;padding:0;background:#f4f4f5;font-family:Inter,system-ui,sans-serif;">
                <table width="100%" cellpadding="0" cellspacing="0" style="background:#f4f4f5;padding:40px 20px;">
                    <tr>
                        <td align="center">
                            <table width="560" cellpadding="0" cellspacing="0" style="background:#ffffff;border-radius:8px;overflow:hidden;box-shadow:0 1px 3px rgba(0,0,0,0.1);">
                                <tr>
                                    <td style="background:#18181b;padding:24px 32px;">
                                        <span style="font-size:18px;font-weight:700;color:#ffffff;letter-spacing:-0.5px;">WS IT Support</span>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding:32px;">
                                        {bodyContent}
                                    </td>
                                </tr>
                                <tr>
                                    <td style="background:#f4f4f5;padding:16px 32px;border-top:1px solid #e4e4e7;">
                                        <p style="font-size:12px;color:#a1a1aa;margin:0;">
                                            Wallstabe &amp; Schneider GmbH &amp; Co. KG
                                        </p>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </body>
            </html>
            """;
    }
}
