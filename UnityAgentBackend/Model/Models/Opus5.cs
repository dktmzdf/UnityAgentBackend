using UnityAgent.Backend.Model.Attributes;

namespace UnityAgent.Backend.Model.Models;

/// <summary>
/// Claude Opus 5 모델 정의입니다.
/// </summary>
[AgentModel(Order = 1)]
public class Opus5 : IModel
{
    public const string ModelId = "claude-opus-5";
    public string Id => ModelId;
    public string DisplayName => "Opus 5";
    public string Description => "에이전트 구축과 코딩에 최적화된 최고 지능 모델입니다.";
    public int MaxOutputTokens => 128_000;
    //실제로는 1M까지 가능하나 비용 문제로 낮춰 구현
    public int ContextWindow => 200_000;
    public SupportThinking SupportThinking => SupportThinking.Support;
}