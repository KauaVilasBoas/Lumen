using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lumen.Mcp.Tests.Support;

internal sealed record TestCaller(
    string? Subject = null,
    string? Scopes = null,
    string? ClientId = null,
    string ScopeClaimType = TestAuthenticationHandler.DefaultScopeClaimType)
{
    public static TestCaller Anonymous { get; } = new();

    public static TestCaller User(Guid userId, string? scopes = null, string? clientId = null)
        => new(userId.ToString(), scopes, clientId);

    public Dictionary<string, string> ToHeaders()
    {
        var headers = new Dictionary<string, string>
        {
            [TestAuthenticationHandler.ScopeClaimTypeHeader] = ScopeClaimType
        };

        if (Subject is not null)
            headers[TestAuthenticationHandler.SubjectHeader] = Subject;

        if (Scopes is not null)
            headers[TestAuthenticationHandler.ScopesHeader] = Scopes;

        if (ClientId is not null)
            headers[TestAuthenticationHandler.ClientIdHeader] = ClientId;

        return headers;
    }
}

internal sealed class TestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";
    public const string SubjectHeader = "X-Test-Subject";
    public const string ScopesHeader = "X-Test-Scopes";
    public const string ScopeClaimTypeHeader = "X-Test-Scope-Claim-Type";
    public const string ClientIdHeader = "X-Test-Client-Id";
    public const string DefaultScopeClaimType = "scope";
    public const string ClientIdClaimType = "client_id";

    public TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var subject = Request.Headers[SubjectHeader].ToString();

        if (string.IsNullOrEmpty(subject))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, subject) };

        var scopes = Request.Headers[ScopesHeader].ToString();

        if (!string.IsNullOrEmpty(scopes))
            claims.Add(new Claim(Request.Headers[ScopeClaimTypeHeader].ToString(), scopes));

        var clientId = Request.Headers[ClientIdHeader].ToString();

        if (!string.IsNullOrEmpty(clientId))
            claims.Add(new Claim(ClientIdClaimType, clientId));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
