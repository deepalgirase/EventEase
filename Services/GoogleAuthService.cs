using System;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Oauth2.v2;
using Google.Apis.Oauth2.v2.Data;
using Google.Apis.Services;
using System.Windows;

namespace EventEase.Services
{
    public static class GoogleAuthService
    {
        // ═══════════════════════════════════════════════════════════════
        // ⚠️ IMPORTANT: Replace these with your actual credentials
        // Get them from: https://console.cloud.google.com/
        // ═══════════════════════════════════════════════════════════════
        private static string GetRequiredEnvVar(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException(
                    $"Missing required environment variable '{name}'. Set it before running Google sign-in.");
            }
            return value.Trim();
        }

        private static string ClientId => GetRequiredEnvVar("EVENTEASE_GOOGLE_CLIENT_ID");
        private static string ClientSecret => GetRequiredEnvVar("EVENTEASE_GOOGLE_CLIENT_SECRET");

        // Scopes - what information we need from Google
        private static readonly string[] Scopes = {
            Oauth2Service.Scope.UserinfoEmail,
            Oauth2Service.Scope.UserinfoProfile
        };

        // ═══════════════════════════════════════════════════════════════
        // MAIN GOOGLE LOGIN METHOD
        // ═══════════════════════════════════════════════════════════════
        public static async Task<GoogleUserInfo> LoginWithGoogleAsync()
        {
            try
            {
                // Create OAuth 2.0 flow
                var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
                {
                    ClientSecrets = new ClientSecrets
                    {
                        ClientId = ClientId,
                        ClientSecret = ClientSecret
                    },
                    Scopes = Scopes
                });

                // Create authorization code receiver (opens browser)
                var codeReceiver = new Google.Apis.Auth.OAuth2.LocalServerCodeReceiver();

                // Perform authorization
                var auth = new AuthorizationCodeInstalledApp(flow, codeReceiver);
                var credential = await auth.AuthorizeAsync("user", CancellationToken.None);

                // Get user information
                var service = new Oauth2Service(new BaseClientService.Initializer
                {
                    HttpClientInitializer = credential,
                    ApplicationName = "EventEase"
                });

                var userInfo = await service.Userinfo.Get().ExecuteAsync();

                // Return user information
                return new GoogleUserInfo
                {
                    Email = userInfo.Email,
                    FullName = userInfo.Name,
                    FirstName = userInfo.GivenName,
                    LastName = userInfo.FamilyName,
                    ProfilePicture = userInfo.Picture,
                    GoogleId = userInfo.Id,
                    IsEmailVerified = userInfo.VerifiedEmail ?? false
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Google login failed: {ex.Message}",
                    "Login Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return null;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // SAVE GOOGLE USER TO DATABASE
        // Creates user if doesn't exist, or returns existing user
        // ═══════════════════════════════════════════════════════════════
        public static bool SaveGoogleUser(
            GoogleUserInfo googleUser,
            out int userId,
            out string fullName,
            out string message)
        {
            userId = 0;
            fullName = "";
            message = "";

            try
            {
                // Check if user already exists
                if (AuthService.EmailExists(googleUser.Email))
                {
                    // User exists - just login
                    return AuthService.LoginWithEmail(
                        googleUser.Email,
                        out userId,
                        out fullName,
                        out message);
                }
                else
                {
                    // New user - register
                    // Generate random password (user won't need it for Google login)
                    string randomPassword = Guid.NewGuid().ToString();

                    bool registered = AuthService.RegisterUser(
                        googleUser.FullName,
                        googleUser.Email,
                        randomPassword,
                        "", // No contact for Google users
                        out message);

                    if (registered)
                    {
                        // Get the newly created user
                        return AuthService.LoginWithEmail(
                            googleUser.Email,
                            out userId,
                            out fullName,
                            out message);
                    }
                    else
                    {
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                message = "Error saving Google user: " + ex.Message;
                return false;
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════
    // GOOGLE USER INFO CLASS
    // ═══════════════════════════════════════════════════════════════
    public class GoogleUserInfo
    {
        public string Email { get; set; }
        public string FullName { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string ProfilePicture { get; set; }
        public string GoogleId { get; set; }
        public bool IsEmailVerified { get; set; }
    }
}