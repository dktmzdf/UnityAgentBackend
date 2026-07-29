using UnityAgent.Backend.Model.Attributes;

namespace UnityAgent.Backend.Model.Models;

/// <summary>
/// Claude Opus 4.8 모델 정의입니다.
/// </summary>
[AgentModel(Order = 6)]
public class Opus48 : IModel
{
    public const string ModelId = "claude-opus-4-8";
    public string Id => ModelId;
    public string DisplayName => "Opus 4.8";
    public string Description => "에이전트 구축과 코딩에 최적화된 최고 지능 모델입니다.";
    public int MaxOutputTokens => 128_000;
    //1000만큼 쓸려면 돈 엄청써야됨;;
    public int ContextWindow => 200_000;
    public SupportThinking SupportThinking => SupportThinking.Support;
}