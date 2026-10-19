/// <summary>
/// Interface for user authentication and credentials management.
/// Registered with <see cref="ServiceLocator"/> to decouple authentication from callers.
/// </summary>
public interface IAuthService
{
    /// <summary>Gets the unique user ID of the authenticated trainee.</summary>
    string CurrentUserId { get; }

    /// <summary>Gets the active JWT bearer token for backend requests.</summary>
    string CurrentAccessToken { get; }

    /// <summary>Gets a value indicating whether the current user is running in offline guest mode.</summary>
    bool IsOfflineGuest { get; }

    /// <summary>
    /// Authenticates a trainee using username/email and password credentials.
    /// </summary>
    /// <param name="emailInput">Username or student email address.</param>
    /// <param name="passwordInput">Secret password or token.</param>
    void LoginUser(string emailInput, string passwordInput);

    /// <summary>Logs in as an offline guest student for local testing.</summary>
    void LoginAsGuest();

    /// <summary>Configures the service for offline guest mode bypass.</summary>
    void SetOfflineGuestMode();
}
