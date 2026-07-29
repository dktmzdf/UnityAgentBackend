using UnityAgent.Backend.Model.Attributes;

namespace UnityAgent.Backend.Model.Models;

/// <summary>
/// Claude Opus 4.6 모델 정의입니다.
/// </summary>
[AgentModel(Order = 4, bIsLegacy = true)]
public sealed class Opus46 : IModel
{
    public const string ModelId = "claude-opus-4-6";
    public string Id => ModelId;
    public string DisplayName => "Opus 4.6";
    public string Description => "구버전 Opus 모델입니다.";
    public int MaxOutputTokens => 128_000;
    //1000만큼 쓸려면 돈 엄청써야됨;;
    public int ContextWindow => 200_000;
    public SupportThinking SupportThinking => SupportThinking.Support;
}