# EventEase

EventEase is an Event Management and Booking Application built with C# and .NET, featuring Google OAuth sign-in and User Account Management.

## Prerequisites

- .NET SDK / Visual Studio (with Windows desktop / .NET workload installed)
- SQL Server (for local database storage)
- A Google Cloud project with an OAuth 2.0 Client ID and Client Secret configured

## Environment Variables

Set the following environment variables before running the application (never hardcode secrets in source files):

- `EVENTEASE_GOOGLE_CLIENT_ID` — Your Google OAuth 2.0 Client ID
- `EVENTEASE_GOOGLE_CLIENT_SECRET` — Your Google OAuth 2.0 Client Secret

### PowerShell Example (User Level)

```powershell
[Environment]::SetEnvironmentVariable("EVENTEASE_GOOGLE_CLIENT_ID", "your-client-id", "User")
[Environment]::SetEnvironmentVariable("EVENTEASE_GOOGLE_CLIENT_SECRET", "your-client-secret", "User")
