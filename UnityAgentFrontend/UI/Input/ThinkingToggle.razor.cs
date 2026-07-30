using Microsoft.AspNetCore.Components;
using UnityAgent.Backend.Model;

namespace UnityAgentFrontend.UI.Input;

public partial class ThinkingToggle
{
    /// <summary>모델 설정 서비스입니다.</summary>
    [Inject] private ModelSettings Settings { get; set; } = null!;

    /// <summary>
    /// 토글을 잠글지 여부입니다. 모델의 능력만 봅니다 —
    /// 현재 설정값(bThinkingEnabled)을 섞으면 토글이 자기 값으로 자기를 잠급니다.
    /// 잠기는 이유는 둘이고(지원 안 함 / 못 끔) 표시는 서로 반대라, 아래 bDisplayOn과 축을 나눕니다.
    /// </summary>
    private bool bLocked => !Settings.bSupportsThinking || !Settings.bCanDisableThinking;

    /// <summary>
    /// 모델이 바뀌었을 때 부모가 호출해 다시 그리게 합니다.
    ///
    /// 이 컴포넌트는 파라미터가 하나도 없어서, 부모가 다시 그려도 Blazor가
    /// "파라미터 안 바뀜"으로 보고 재렌더를 건너뜁니다. 그래서 부모의
    /// StateHasChanged만으로는 잠금 상태가 갱신되지 않아 @ref로 직접 깨웁니다.
    /// </summary>
    public void Refresh() => StateHasChanged();

    /// <summary>
    /// 화면에 표시할 사고 상태입니다. 실제로 API에 나가는 값과 일치해야 합니다.
    /// 지원 안 하면 무조건 꺼짐, 못 끄면 무조건 켜짐, 나머지는 설정대로입니다.
    /// 저장된 설정을 그대로 그리면 "꺼짐인데 과금됨"이 됩니다.
    /// </summary>
    private bool bDisplayOn => Settings.bSupportsThinking
                               && (!Settings.bCanDisableThinking || Settings.bThinkingEnabled);

    /// <summary>토글 상태를 전환합니다. 잠긴 모델에서는 무시합니다.</summary>
    /// input의 disabled로도 막지만, 값이 바뀔 경로를 여기서도 닫아둡니다.
    private void Toggle()
    {
        if (bLocked)
            return;

        Settings.bThinkingEnabled = !Settings.bThinkingEnabled;
    }

    /// <summary>라벨 색상입니다. 저장된 설정이 아니라 실제 표시 상태를 따릅니다.</summary>
    private string LabelColorClass => bDisplayOn ? "text-white" : "text-[#666]";

    /// <summary>트랙 CSS 클래스입니다.</summary>
    private string TrackClass => bDisplayOn ? "think-on" : "think-off";

    /// <summary>툴팁 문구입니다. 잠긴 이유가 두 가지라 구분해서 알려줍니다.</summary>
    private string TooltipText =>
        !Settings.bSupportsThinking ? "이 모델은 확장된 사고를 지원하지 않습니다."
        : !Settings.bCanDisableThinking ? "이 모델은 사고가 항상 켜져 있어 끌 수 없습니다."
        : "복잡한 로직 처리를 위한 심층 추론을 활성화합니다.";
}
