using UnityAgent.Backend.Model.Attributes;

namespace UnityAgent.Backend.Model.Models;

/// <summary>
/// Claude Fable 5 모델 정의입니다.
/// </summary>
[AgentModel(Order = 99)]
public class Fable5 /*: IModel*/
{
    //미구현
    //왜냐면 다른 모델과 다르게 추가로 구현해야하는 부분이 있음
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int MaxOutputTokens { get; }
    public int ContextWindow { get; }
}