using UnityAgent.Backend.Model.Attributes;

namespace UnityAgent.Backend.Model.Models;

/// <summary>
/// Claude Sonnet 5 모델 정의입니다.
/// </summary>
[AgentModel(Order = 2)]
public class Sonnet5 : IModel
{
    public const string ModelId = "claude-sonnet-5";
    public string Id => ModelId;
    public string DisplayName => "Sonnet 5";
    public string Description => "속도와 지능의 최적 균형을 갖춘 모델입니다.";
    public int MaxOutputTokens => 128_000;
    public int ContextWindow => 200_000;
    public SupportThinking SupportThinking => SupportThinking.Support;
}