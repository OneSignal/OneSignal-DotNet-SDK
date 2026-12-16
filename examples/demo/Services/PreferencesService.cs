using Microsoft.Maui.Storage;

namespace OneSignalDemo.Services;

public class PreferencesService
{
    private const string KeyConsentRequired = "consent_required";
    private const string KeyPrivacyConsent = "privacy_consent";
    private const string KeyExternalUserId = "external_user_id";
    private const string KeyIamPaused = "iam_paused";
    private const string KeyLanguage = "language";
    private const string KeyJwtToken = "jwt_token";

    public bool ConsentRequired
    {
        get => Preferences.Get(KeyConsentRequired, false);
        set => Preferences.Set(KeyConsentRequired, value);
    }

    public bool PrivacyConsent
    {
        get => Preferences.Get(KeyPrivacyConsent, false);
        set => Preferences.Set(KeyPrivacyConsent, value);
    }

    /// <summary>
    /// The user the cached JWT belongs to. The SDK's own external ID can differ.
    /// </summary>
    public string? ExternalUserId
    {
        get => Preferences.Get(KeyExternalUserId, (string?)null);
        set
        {
            if (value == null)
                Preferences.Remove(KeyExternalUserId);
            else
                Preferences.Set(KeyExternalUserId, value);
        }
    }

    public string? JwtToken
    {
        get => Preferences.Get(KeyJwtToken, (string?)null);
        set
        {
            if (string.IsNullOrEmpty(value))
                Preferences.Remove(KeyJwtToken);
            else
                Preferences.Set(KeyJwtToken, value);
        }
    }

    public bool IamPaused
    {
        get => Preferences.Get(KeyIamPaused, false);
        set => Preferences.Set(KeyIamPaused, value);
    }

    public string Language
    {
        get => Preferences.Get(KeyLanguage, "");
        set => Preferences.Set(KeyLanguage, value);
    }
}
