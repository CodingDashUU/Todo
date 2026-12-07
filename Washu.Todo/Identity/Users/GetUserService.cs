namespace Washu.Todo.Identity.Users;

using Authentication;
using Blazor;
using Extensions;
using Mediator;
using Microsoft.AspNetCore.Components;

public sealed class GetUserService(
    CurrentUser currentUser,
    ISender sender,
    NavigationManager navManager)
{
    public async Task<ApplicationUserInfo> GetOrRedirectAsync()
    {
        var principal = await currentUser.GetUserAsync();
        if (principal is { UserId: { } userId, SecurityStamp: { } securityStamp }
            && await sender.Send(new FindUserByIdQuery(userId)) is { } user
            && user.SecurityStamp == securityStamp) return ApplicationUserInfo.FromUser(user);
        Redirect();
        return new ApplicationUserInfo();
    }
    private void Redirect() => navManager.NavigateTo($"{IdentityRoutes.SignOut}?auditUser=False", forceLoad: true);
}
