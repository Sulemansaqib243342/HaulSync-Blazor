using HaulSync.Models;
using HaulSync.Services;
using Microsoft.AspNetCore.Components;

namespace HaulSync.Components.Shared;

/// <summary>Base class for role pages: sends the visitor away if they are logged out or have the wrong role.</summary>
public abstract class RolePage : ComponentBase
{
    [Inject] protected SessionState S { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;
    protected abstract string? Role { get; }
    protected User Me => S.Me!;
    protected bool Allowed { get; private set; }
    protected override void OnInitialized()
    {
        if (S.Me == null) { Nav.NavigateTo("/"); return; }
        if (S.Me.Role != "dispatcher" && S.Me.Verify != "Approved") { Nav.NavigateTo("/verify"); return; }
        if (Role != null && S.Me.Role != Role) { Nav.NavigateTo(S.Home); return; }
        Allowed = true;
    }
}
