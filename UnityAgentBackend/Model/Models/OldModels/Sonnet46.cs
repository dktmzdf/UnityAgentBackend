using UnityAgent.Backend.Model.Attributes;

namespace UnityAgent.Backend.Model.Models;

/// <summary>
/// Claude Sonnet 4.6 모델 정의입니다.
/// </summary>
[AgentModel(Order = 5, bIsLegacy = true)]
public sealed class Sonnet46 : IModel
{
    public const string ModelId = "claude-sonnet-4-6";
    public string Id => ModelId;
    public string DisplayName => "Sonnet 4.6";
    public string Description => "구버전 Sonnet 모델입니다.";
    public int MaxOutputTokens => 64_000;
    public int ContextWindow => 200_000;
    public SupportThinking SupportThinking => SupportThinking.Support;
}