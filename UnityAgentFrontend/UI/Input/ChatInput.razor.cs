using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UnityAgent.Backend.Conversation;
using UnityAgentFrontend.Infrastructure;

namespace UnityAgentFrontend.UI.Input;

public partial class ChatInput : JsComponentBase
{
    /// <summary>메시지 전송 콜백입니다.</summary>
    [Parameter] public EventCallback<UserInput> OnSend { get; set; }
    
    /// <summary>현재 컨텍스트 토큰 수입니다. TokenMeter에 전달합니다.</summary>
    [Parameter] public long ContextTokens { get; set; }

    /// <summary>응답을 생성 중인지입니다. true면 전송 버튼 자리에 정지 버튼이 나옵니다.</summary>
    [Parameter] public bool bIsReceiving { get; set; }

    /// <summary>정지 버튼 클릭 콜백입니다.</summary>
    [Parameter] public EventCallback OnStop { get; set; }
    
    /// <summary>textarea 요소 참조입니다.</summary>
    private ElementReference TextAreaRef;
    
    /// <summary>.NET에서 JS가 호출할 수 있는 참조입니다.</summary>
    private DotNetObjectReference<ChatInput>? DotNetRef;

    /// <summary>모드 스위처 컴포넌트 참조입니다.</summary>
    /// Ref는 ModeSwitcher를 그대로 가져와서 사용할려고
    private ModeSwitcher ModeSwitcherRef = null!;
    
    /// <summary>커맨드 팝업 참조입니다.</summary>
    private CommandPopup CmdPopup = null!;
    
    /// <summary>멘션 팝업 참조입니다.</summary>
    private MentionPopup MenPopup = null!;
    
    /// <summary>이미지 첨부 컴포넌트 참조입니다. 첫 렌더 전에는 null입니다.</summary>
    /// 이미지를 첨부하기전까지는 존재하지않는데 사용자가 이미지를 넣을수도 있고 안넣을수도 있어서 null check를 해야됨
    private ImagePicker? ImagePickerRef;

    /// <summary>사고 토글 참조입니다. 모델이 바뀌면 잠금·표시를 갱신하라고 직접 부릅니다.</summary>
    /// 파라미터가 없는 컴포넌트라 부모가 다시 그려도 Blazor가 재렌더를 건너뛰기 때문입니다.
    private ThinkingToggle? ThinkingToggleRef;

    /// <summary>textarea 바인딩 값입니다. 변경 시 커맨드 팝업을 갱신합니다.</summary>
    /// 지금까지는 그냥 후처리 할필요없이 써도 됐는데 커맨드가 들어가서 그만....
    private string InputText
    {
        get;
        set
        {
            field = value;
            CmdPopup.Update(value);
            MenPopup.Update(value);
        }
    } = "";

    /// <summary>JS 모듈 로드 후 키 바인딩을 설정합니다.</summary>
    protected override async Task OnModuleLoaded()
    {
        DotNetRef = DotNetObjectReference.Create(this);
        await Module.InvokeVoidAsync("setupKeyBindings", TextAreaRef, DotNetRef);
    }
    
    /// <summary>Shift+Tab 시 JS에서 호출됩니다.</summary>
    [JSInvokable]
    public void CycleMode()
    {
        ModeSwitcherRef.CycleMode();
    }
    
    /// <summary>팝업에서 방향키로 항목을 탐색합니다.</summary>
    [JSInvokable]
    public async Task PopupNavigate(int Direction) => await CmdPopup.Navigate(Direction);

    /// <summary>팝업에서 현재 선택된 항목을 적용합니다.</summary>
    [JSInvokable]
    public void PopupSelect()
    {
        string? Result = CmdPopup.Select();

        if (Result is not null)
        {
            InputText = Result;
            StateHasChanged();
        }
    }

    /// <summary>팝업을 닫습니다.</summary>
    [JSInvokable]
    public void PopupClose() => CmdPopup.Close();

    // ── 멘션 팝업 ──────────────────────────────────────────────

    /// <summary>멘션 팝업에서 방향키로 항목을 탐색합니다.</summary>
    [JSInvokable]
    public async Task MentionNavigate(int Direction) => await MenPopup.Navigate(Direction);

    /// <summary>멘션 팝업에서 Enter로 최종 선택합니다.</summary>
    [JSInvokable]
    public void MentionSelect()
    {
        string? Path = MenPopup.Select();
        if (Path is null) 
            return;

        int AtIndex = InputText.LastIndexOf('@');
        if (AtIndex < 0) 
            return;

        InputText = InputText[..AtIndex] + Path + " ";
        
        StateHasChanged();
    }

    /// <summary>멘션 팝업에서 Tab으로 드릴다운/선택합니다.</summary>
    [JSInvokable]
    public void MentionTab()
    {
        string? Result = MenPopup.Tab();
        if (Result is null) 
            return;

        int AtIndex = InputText.LastIndexOf('@');
        if (AtIndex < 0) 
            return;

        InputText = Result.EndsWith('/')
            ? InputText[..AtIndex] + "@" + Result
            : InputText[..AtIndex] + Result + " ";
        
        StateHasChanged();
    }

    /// <summary>멘션 팝업에서 ← 키로 상위 이동합니다.</summary>
    [JSInvokable]
    public void MentionGoBack()
    {
        string? Result = MenPopup.GoBack();
        if (Result is null) 
            return;

        int AtIndex = InputText.LastIndexOf('@');
        if (AtIndex < 0) 
            return;

        //안녕 내가 궁금한 에셋은 @qweqwe 야
        //위 예시에서 @만 날릴려고 InputText[..AtIndex]를 덧붙임
        InputText = InputText[..AtIndex] + "@" + Result;
        StateHasChanged();
    }

    /// <summary>멘션 팝업을 닫습니다.</summary>
    [JSInvokable]
    public void MentionClose() => MenPopup.Close();

    /// <summary>정지 버튼을 눌렀을 때 호출됩니다.</summary>
    private async Task HandleStop() => await OnStop.InvokeAsync();

    /// <summary>폼 제출 시 메시지를 전송합니다.</summary>
    private async Task HandleSubmit()
    {
        // 생성 중에는 전송 버튼이 정지로 바뀌어 있으므로, Enter 제출도 같이 막습니다.
        if (bIsReceiving)
            return;

        string Trimmed = InputText.Trim();
        bool bHasImage = ImagePickerRef?.ImageBase64 is not null;

        if (string.IsNullOrEmpty(Trimmed) && !bHasImage)
            return;

        UserInput Input = new(Trimmed, ImagePickerRef?.ImageMediaType, ImagePickerRef?.ImageBase64);

        InputText = "";
        
        if (ImagePickerRef is not null)
            await ImagePickerRef.Clear();
        
        await OnSend.InvokeAsync(Input);
    }
}