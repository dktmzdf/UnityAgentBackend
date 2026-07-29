namespace UnityAgent.Backend.Model;

/// <summary>모델의 사고 종류.</summary>
public enum SupportThinking
{
    Support,            //지원하고 사고를 끌수있음
    ForceNotSupport,    //지원안함
    ForceSupport        //사고가 반드시 켜져있음
}
/// <summary>팀 메시지의 종류입니다.</summary>
public enum MessageType
{
    /// <summary>일반 대화 메시지입니다.</summary>
    Chat,

    /// <summary>제어 명령입니다 (shutdown 등).</summary>
    Command
}
/// <summary>
/// 모델 정의 인터페이스입니다.
/// 각 모델 클래스가 이 인터페이스를 구현합니다.
/// </summary>
public interface IModel
{
    /// <summary>Claude API 모델 ID입니다 (예: "claude-opus-4-6").</summary>
    /// 클로드에서 사용하는 진짜 ID
    string Id { get; }

    /// <summary>UI에 표시할 모델 이름입니다 (예: "Claude Opus 4.6").</summary>
    /// 우리가 보여줄 ID
    string DisplayName { get; }

    /// <summary>모델 설명입니다.</summary>
    string Description { get; }

    /// <summary>최대 출력 토큰 수입니다.</summary>
    int MaxOutputTokens { get; }

    /// <summary>컨텍스트 윈도우 크기입니다.</summary>
    int ContextWindow { get; }
    
    /// <summary>확장된 사고를 지원하는 모델인지 여부입니다. Haiku는 지원하지 않습니다.</summary>
    SupportThinking SupportThinking { get; }
   
    /// <summary>안전 분류기 거절 시 대신 시도할 모델 ID입니다. null이면 재시도하지 않습니다.</summary>현
    string? FallbackModelId => null;
};
