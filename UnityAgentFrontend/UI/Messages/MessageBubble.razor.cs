using Microsoft.AspNetCore.Components;
using UnityAgent.Backend.Chat;

namespace UnityAgentFrontend.UI.Messages;

public partial class MessageBubble
{
    /// <summary>표시할 메시지입니다.</summary>
    [Parameter] public ChatUIMessage UIMessage { get; set; } = null!;
}