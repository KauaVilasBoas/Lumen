using System.Collections.Concurrent;
using Lumen.Authorization.Contracts;
using Lumen.Modularity;

namespace Lumen.Mcp.Tests.Support;

internal sealed class InMemoryUserPermissionService : IUserPermissionService
{
    private readonly ConcurrentDictionary<Guid, HashSet<string>> _permissionsByUser = new();

    public void Grant(Guid userId, params string[] permissionCodes)
        => _permissionsByUser[userId] = new HashSet<string>(permissionCodes, StringComparer.Ordinal);

    public Task<HashSet<string>> GetPermissionsAsync(
        Guid userId,
        Guid? scopeId = null,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_permissionsByUser.GetValueOrDefault(userId) ?? []);

    public Task<bool> HasPermissionAsync(
        Guid userId,
        string permissionCode,
        Guid? scopeId = null,
        CancellationToken cancellationToken = default)
        => Task.FromResult(
            _permissionsByUser.TryGetValue(userId, out var permissions) && permissions.Contains(permissionCode));
}

internal sealed class FixedTenantScopeAccessor : ITenantScopeAccessor
{
    public Guid? ScopeId { get; set; }

    public Guid? GetCurrentScopeId() => ScopeId;
}

internal sealed class ThrowingTenantScopeAccessor : ITenantScopeAccessor
{
    public Guid? GetCurrentScopeId() => throw new InvalidOperationException(SampleNames.FailureMessage);
}

internal sealed class RecordingEventBus : IEventBus
{
    private readonly ConcurrentQueue<IIntegrationEvent> _published = new();

    public Exception? FailWith { get; set; }

    public CancellationToken LastCancellationToken { get; private set; }

    public IReadOnlyList<TEvent> Published<TEvent>() where TEvent : IIntegrationEvent
        => _published.OfType<TEvent>().ToList();

    public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent
    {
        _published.Enqueue(integrationEvent);
        LastCancellationToken = cancellationToken;

        return FailWith is null ? Task.CompletedTask : Task.FromException(FailWith);
    }
}

public sealed class ToolExecutionLog
{
    private readonly ConcurrentQueue<string> _executed = new();

    public IReadOnlyCollection<string> Executed => _executed;

    public void Record(string primitiveName) => _executed.Enqueue(primitiveName);
}
