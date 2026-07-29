using UnityAgent.Backend.Model.Attributes;

namespace UnityAgent.Backend.Model.Models;

//Fable 5
//이 모델은 다른 모델과 비슷하나 다른 방식으로 동작하는게 있음
// 1. 사고가 언제나 켜져있음
// 2. 따로 명시하지 않는 경우 사고 블록이 넘어오지않음. 내 생각엔 모델의 추출을 막을려고 하는것같음
// 3. 보안 및 테러 방지목적으로 refusal되어 다른 낮은 모델로 실행되는 경우가 있음
// thinking.display가 omitted로 설정하는 경우 빈 내용와 시그니처가 넘어옴. 사고하고있다를 보여주는 설정
// thinking.display가 summarized로 설정하는 경우 사고가 요약해서 넘어옴

/// <summary>
/// Claude Fable 5 모델 정의입니다.
/// </summary>
[AgentModel(Order = 0)]
public class Fable5 : IModel
{
    public const string ModelId = "claude-fable-5";
    public string Id => ModelId;
    public string DisplayName => "Fable 5";
    public string Description => "가장 강력한 모델입니다. 사고가 항상 켜져 있고 비용이 2배입니다.";
    public int MaxOutputTokens => 128_000;//128,000
    //실제 컨텍스트는 1M까지 가능하나 비용 문제로 낮춰 구현
    public int ContextWindow => 400_000;//400,000
    public SupportThinking SupportThinking => SupportThinking.ForceSupport;
    //거절시 Opus 5로 재시도
    public string? FallbackModelId => Opus5.ModelId;
}