using System.Text.Json;
using Anthropic.Models.Messages;
using Block = UnityAgent.Backend.Core.Block;

namespace UnityAgent.Backend.Conversation;

/// <summary>
/// Claude API 대화 히스토리를 관리합니다.
/// MessageSpan 기반으로 사용자 턴과 API 호출 결과를 구조화하여 저장합니다.
/// </summary>
/// MessageSpan를 관리하는 함수
public class Conversation
{
    /// <summary>메시지 구간(사용자 1턴) 목록입니다.</summary>
    private readonly List<MessageSpan> MessageSpans = [];
    
    /// <summary>마지막 AssistantSpan의 입력 토큰 수입니다. 현재 컨텍스트 윈도우 사용량을 나타냅니다.</summary>
    public long ContextTokens => MessageSpans.SelectMany(E => E.AssistantSpans).LastOrDefault()?.InputTokens ?? 0;

    
    /// <summary>MessageSpan을 추가하고 반환합니다.</summary>
    /// 대화의 시작은 유저가 입력한걸 보내는것 부터 시작함으로 MessageSpan의 생성은 유저 Input이 가장 먼저 옴
    public MessageSpan AddMessageSpan(UserInput Input)
    {
        MessageSpan MessageSpan = new() { UserInput = Input };
        MessageSpans.Add(MessageSpan);
        
        return MessageSpan;
    }
    
    /// <summary>
    /// 도메인 모델을 Anthropic API 메시지 형식으로 변환합니다.
    /// API는 user ↔ assistant 교대를 요구하며, tool_result는 user role로 전송합니다.
    /// 예: [user] → [assistant: text+tool_use] → [user: tool_result] → [assistant: text] …
    /// </summary>
    /// 지금까지의 도메인 모델(MessageSpan 같은 것)을 Anthropic API가 원하는 방식으로 변환해주는 함수
    public List<MessageParam> ToAnthropicMessages()
    {
        List<MessageParam> Messages = [];

        foreach (MessageSpan MessageSpan in MessageSpans)
        {
            // user 메시지입니다. 
            if (MessageSpan.UserInput is not null)
                Messages.Add(ConvertUserInput(MessageSpan.UserInput));

            // Assistant 메세지 입니다.
            foreach (AssistantSpan Span in MessageSpan.AssistantSpans)
            {
                // Assistant 대답
                Messages.Add(ConvertAssistantBlocks(Span.AssistantBlocks));
                
                // Assistant 도구 실행 결과
                //user 메세지로 취급됨
                if (Span.ToolExecutions.Count > 0)
                    Messages.Add(ConvertToolResults(Span.ToolExecutions));
            }
        }
        
        return Messages;
    }
    /// <summary>
    /// UserInput을 Anthropic API 메시지로 변환합니다.
    /// 이미지가 없으면 텍스트 전용, 있으면 이미지 + 텍스트 블록으로 구성합니다.
    /// </summary>
    private static MessageParam ConvertUserInput(UserInput Input)
    {
        //이미지는 여러개를 보낼수있어서...
        List<ContentBlockParam> Blocks = [];

        // 이미지 블록을 먼저 추가 Claude가 이미지를 먼저 인식하도록
        if (Input.bHasImage)
        {
            //ImageBlockParam API는 클로드에서 만듬
            Blocks.Add(new ImageBlockParam
            {
                Source = new Base64ImageSource { MediaType = Input.ImageMediaType!, Data = Input.ImageBase64! }
            });
        }
        
        // 텍스트 추가
        // 문제가 지금 이미지만 덜렁 보내면 에러가 나기 때문에 더미를 붙임 리포트할것
        if(Input.bHasImage && string.IsNullOrEmpty(Input.Text)) Blocks.Add(new TextBlockParam { Text = "Check Image" });
        else Blocks.Add(new TextBlockParam { Text = Input.Text });
        
        return new MessageParam { Role = Role.User, Content = Blocks };
    }

    /// <summary>
    /// 도메인 Block 목록을 Anthropic API 어시스턴트 메시지로 변환합니다.
    /// </summary>
    private static MessageParam ConvertAssistantBlocks(IReadOnlyList<Block> Blocks)
    {
        List<ContentBlockParam> ContentBlocks = new List<ContentBlockParam>();

        foreach (Block Block in Blocks)
        {
            switch (Block)
            {
                case Block.Text { Content: { } Content }:
                {
                    ContentBlocks.Add(new TextBlockParam { Text = Content });
                    break;
                }

                //Signature가 없으면 API쪽에서 거부때림
                case Block.Thinking { Content: { } Content, Signature: { } Signature }:
                {
                    ContentBlocks.Add(new ThinkingBlockParam { Thinking = Content, Signature = Signature });
                    break;
                }
                
                case Block.ToolUse { Id: { } Id, Name: { } Name, InputJson: { } InputJson }:
                {
                    Dictionary<string, JsonElement> ParsedInput = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(InputJson) ?? new Dictionary<string, JsonElement>();
                    ContentBlocks.Add(new ToolUseBlockParam { ID = Id, Name = Name, Input = ParsedInput });
                    break;
                }
            }
        }
        
        return new MessageParam { Role = Role.Assistant, Content = ContentBlocks };
    }
    
    /// <summary>
    /// 도구 실행 결과를 Anthropic API user 메시지(ToolResult)로 변환합니다.
    /// </summary>
    /// User에 툴결과를 넣음
    private static MessageParam ConvertToolResults(IReadOnlyList<AssistantSpan.ToolExecution> Executions)
    {
        List<ContentBlockParam> ResultBlocks = Executions.Select(E => (ContentBlockParam)new ToolResultBlockParam
        {
            ToolUseID = E.ToolUseId,
            Content = E.Output,
            IsError = E.bIsError ? true : null
        }).ToList();
        
        return new MessageParam { Role = Role.User, Content = ResultBlocks };
    }
    
    /// <summary>
    /// 대화 내역을 초기화합니다.
    /// </summary>
    public void Clear()
    {
        MessageSpans.Clear();
    }

    /// <summary>
    /// 도구 사용사용중 취소 되었을때 문제가 생기는 지점을 해결하는 함수
    /// 스트리밍 중 / 권한 대기 중 / 도구 실행 중 등등의 상황에서 ID를 받던 도중 취소되거나 User로 끝나버릴때 대화가 진행이 안되기에
    /// MessageSpan를 수정(400에러 수정)
    /// </summary>
    public void CancelSpan()
    {
        //아무것도 없는데 할 필요는 없음
        if(MessageSpans.Count == 0)
            return;
        
        MessageSpan Span = MessageSpans[^1];
        // 결과가 없는 tool_use마다 중단시 수정
        // ID를 받을려는 도중 터짐
        foreach (AssistantSpan AssistantSpan in Span.AssistantSpans)
        {
            HashSet<string> Paired = AssistantSpan.ToolExecutions.Select(E => E.ToolUseId).ToHashSet();

            foreach (Block.ToolUse ToolUse in AssistantSpan.AssistantBlocks.OfType<Block.ToolUse>())
            {
                // Add가 false면 이미 결과가 있는거
                if (!Paired.Add(ToolUse.Id))
                    continue;
                
                // 문구가 영어인 건 모델이 읽는 컨텍스트라 시스템 프롬프트와 언어를 맞추기 위함입니다.
                AssistantSpan.ToolExecutions.Add(new AssistantSpan.ToolExecution(
                    ToolUse.Id, ToolUse.Name, "Tool execution was cancelled by the user.", bIsError: true));
            }
        }

        //   user로 끝나면 다음 턴의 user 메시지와 연속되어 400입니다.
        //    1번이 tool_result를 채우면 ConvertToolResults가 Role.User를 뱉으므로,
        //    짝을 맞추는 행위 자체가 이 위반을 만듭니다. 그래서 두 단계가 세트입니다.
        //    AssistantSpans가 비었으면 마지막이 UserInput, ToolExecutions가 있으면 마지막이 tool_result입니다.
        // 잘모르겠어서 AI 사용
        // 음 여기들어왔을때는 User메세지를 보내자마자 취소되어서 MessageSpan에 User메세지만 남아있을때임
        // LLM이랑 대화할때는 LLM이 이전기억이 없으므로 이전 메세지를 요약해서 보내는데 문제는 User메세지가 연속으로 있을때임
        // 알다시피 클로드 코드 정책상 User메세지를 연속으로 보낼경우 응답 거부로 400이 날라옴
        // 따라서 User가 연속으로 되어있을경우 AssistantSpans를 붙여줌
        bool bEndsWithUser = Span.AssistantSpans.Count == 0
                             || Span.AssistantSpans[^1].ToolExecutions.Count > 0;

        if (bEndsWithUser)
        {
            Span.AssistantSpans.Add(new AssistantSpan
            {
                AssistantBlocks = [new Block.Text("[Request cancelled by the user.]")]
            });
        }
    }
    
    /// <summary>
    /// 대화 히스토리를 요약 텍스트로 교체합니다.
    /// 기존 MessageSpan을 모두 지우고, 요약을 assistant 메시지로 담은 MessageSpan 하나를 추가합니다.
    /// </summary>
    public void Compact(string Summary)
    {
        MessageSpans.Clear();
        
        MessageSpans.Add(new MessageSpan
        {
            //왜 유저가 아니라 Assistant지?
            //왜냐면 요약본을 보낼때 유저로 보낼텐데 그전에 유저에 내용이 있으면 LLM에서 무시해버리니깐...
            AssistantSpans = { new AssistantSpan { AssistantBlocks = [new Block.Text(Summary)] } }
        });
    }
}