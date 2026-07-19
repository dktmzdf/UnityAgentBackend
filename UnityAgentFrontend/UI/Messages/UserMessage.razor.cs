using Microsoft.AspNetCore.Components;
using UnityAgent.Backend.Chat;

namespace UnityAgentFrontend.UI.Messages;

public partial class UserMessage
{
    /// <summary>표시할 유저 메시지입니다.</summary>
    [Parameter] public ChatUIMessage.User Message { get; set; } = null!;
}