using Microsoft.AspNetCore.Components;
using UnityAgent.Backend.Chat;

namespace UnityAgentFrontend.UI.Messages;

public partial class FallbackMessage
{
    /// <summary>표시할 폴백 알림 메시지입니다.</summary>
    [Parameter] public ChatUIMessage.Fallback Message { get; set; } = null!;
}
