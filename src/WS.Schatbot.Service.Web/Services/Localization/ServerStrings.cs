namespace WS.Schatbot.Service.Web.Services.Localization;

/// <summary>
/// Server-side translations for user-facing strings returned in API responses
/// (auth error messages, etc.) and for outbound emails. Kept as a small in-memory
/// dictionary to avoid the .resx/satellite-assembly overhead — we only have two
/// languages and a couple dozen strings.
/// </summary>
public static class ServerStrings
{
    public const string DefaultLanguage = "de";

    private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Translations = new()
    {
        ["de"] = new Dictionary<string, string>
        {
            // --- Auth errors ---
            ["auth.email_already_registered"] = "Diese E-Mail-Adresse ist bereits registriert.",
            ["auth.invalid_credentials"] = "Ungültige E-Mail-Adresse oder ungültiges Passwort.",
            ["auth.user_not_found"] = "Benutzer nicht gefunden.",
            ["auth.invalid_or_expired_code"] = "Ungültiger oder abgelaufener Bestätigungscode.",
            ["auth.email_already_verified"] = "E-Mail-Adresse ist bereits bestätigt.",
            ["auth.current_password_incorrect"] = "Aktuelles Passwort ist falsch.",
            ["auth.too_many_requests"] = "Zu viele Anfragen. Bitte in {0}s erneut versuchen.",

            // --- Email subjects ---
            ["email.welcome.subject"] = "Willkommen beim WS IT-Support",
            ["email.verify.subject"] = "E-Mail-Adresse bestätigen — WS IT-Support",
            ["email.reset.subject"] = "Passwort zurücksetzen — WS IT-Support",

            // --- Email body — Welcome ---
            ["email.welcome.title"] = "Willkommen beim WS IT-Support, {0}!",
            ["email.welcome.hi"] = "Hallo {0},",
            ["email.welcome.body1"] = "Ihr Konto wurde erstellt. Sie können den WS IT-Support-Chat jetzt nutzen, um Hilfe bei IT-Fragen oder -Problemen zu erhalten.",
            ["email.welcome.body2"] = "Bitte bestätigen Sie zunächst Ihre E-Mail-Adresse.",

            // --- Email body — Verify ---
            ["email.verify.title"] = "E-Mail-Adresse bestätigen",
            ["email.verify.body"] = "Verwenden Sie den unten stehenden Bestätigungscode, um Ihre E-Mail-Adresse zu bestätigen. Der Code läuft in <strong>15 Minuten</strong> ab.",
            ["email.verify.ignore"] = "Wenn Sie kein Konto erstellt haben, können Sie diese E-Mail ignorieren.",

            // --- Email body — Reset ---
            ["email.reset.title"] = "Passwort zurücksetzen",
            ["email.reset.body"] = "Verwenden Sie den unten stehenden Code, um Ihr Passwort zurückzusetzen. Der Code läuft in <strong>15 Minuten</strong> ab.",
            ["email.reset.ignore"] = "Wenn Sie keine Passwortzurücksetzung angefordert haben, können Sie diese E-Mail ignorieren.",

            // --- Bot system prompt directive ---
            ["bot.language_directive"] = "WICHTIG: Antworten Sie immer auf Deutsch, es sei denn, der Benutzer schreibt in einer anderen Sprache.",
            ["bot.tool.created_ticket"] = "Ticket erstellt — {0}",
            ["bot.tool.created_ticket_with_dept"] = "Ticket erstellt — {0} (→ {1})",
        },

        ["en"] = new Dictionary<string, string>
        {
            // --- Auth errors ---
            ["auth.email_already_registered"] = "Email already registered.",
            ["auth.invalid_credentials"] = "Invalid email or password.",
            ["auth.user_not_found"] = "User not found.",
            ["auth.invalid_or_expired_code"] = "Invalid or expired verification code.",
            ["auth.email_already_verified"] = "Email already verified.",
            ["auth.current_password_incorrect"] = "Current password is incorrect.",
            ["auth.too_many_requests"] = "Too many requests. Try again in {0}s.",

            // --- Email subjects ---
            ["email.welcome.subject"] = "Welcome to WS IT Support",
            ["email.verify.subject"] = "Verify your email — WS IT Support",
            ["email.reset.subject"] = "Reset your password — WS IT Support",

            // --- Email body — Welcome ---
            ["email.welcome.title"] = "Welcome to WS IT Support, {0}!",
            ["email.welcome.hi"] = "Hi {0},",
            ["email.welcome.body1"] = "Your account has been created. You can now use the WS IT Support Chat to get help with any IT questions or issues.",
            ["email.welcome.body2"] = "Please verify your email address to get started.",

            // --- Email body — Verify ---
            ["email.verify.title"] = "Verify your email address",
            ["email.verify.body"] = "Use the verification code below to confirm your email address. This code expires in <strong>15 minutes</strong>.",
            ["email.verify.ignore"] = "If you did not create an account, you can safely ignore this email.",

            // --- Email body — Reset ---
            ["email.reset.title"] = "Reset your password",
            ["email.reset.body"] = "Use the code below to reset your password. This code expires in <strong>15 minutes</strong>.",
            ["email.reset.ignore"] = "If you did not request a password reset, you can safely ignore this email.",

            // --- Bot system prompt directive ---
            ["bot.language_directive"] = "IMPORTANT: Always reply in English unless the user writes in a different language.",
            ["bot.tool.created_ticket"] = "Created ticket — {0}",
            ["bot.tool.created_ticket_with_dept"] = "Created ticket — {0} (→ {1})",
        }
    };

    public static string Get(string key, string? language = null, params object[] args)
    {
        var lang = Normalize(language);
        var dict = Translations.TryGetValue(lang, out var d) ? d : Translations[DefaultLanguage];
        if (!dict.TryGetValue(key, out var template))
        {
            // Fall back to the default language, then to the key itself.
            if (lang != DefaultLanguage && Translations[DefaultLanguage].TryGetValue(key, out var fallback))
                template = fallback;
            else
                return key;
        }
        return args.Length == 0 ? template : string.Format(template, args);
    }

    public static string Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return DefaultLanguage;
        var code = language.Trim().ToLowerInvariant();
        // Strip region (e.g., "de-DE" → "de")
        var dash = code.IndexOf('-');
        if (dash > 0) code = code[..dash];
        return code is "de" or "en" ? code : DefaultLanguage;
    }
}
