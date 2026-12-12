namespace Washu.Todo.Identity.Users;

using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

/// <summary>
/// Provides the current circuit's principal to handlers.
/// The principal is loaded on demand because child components may issue sender
/// requests before an asynchronously initialized layout has finished rendering.
/// </summary>
public sealed class CurrentUser : IDisposable
{
    private readonly AuthenticationStateProvider _provider;
    private readonly IHttpContextAccessor _accessor;
    private Task<AuthenticationState>? _cachedAuthenticationState;

    public CurrentUser(AuthenticationStateProvider provider, IHttpContextAccessor accessor)
    {
        _provider = provider;
        _accessor = accessor;
        _provider.AuthenticationStateChanged += OnAuthenticationStateChanged;
    }

    public ClaimsPrincipal User { get; private set; } = new();

    public async Task<ClaimsPrincipal> GetUserAsync()
    {
        try
        {
            var state = await (_cachedAuthenticationState ??= _provider.GetAuthenticationStateAsync());
            return User = state.User;
        }
        catch (InvalidOperationException)
        {
            if (_accessor.HttpContext is not { User: var user }) throw;
            return user;
        }
    }

    private void OnAuthenticationStateChanged(Task<AuthenticationState> task) =>
        _cachedAuthenticationState = task;

    public void Dispose() => _provider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
}