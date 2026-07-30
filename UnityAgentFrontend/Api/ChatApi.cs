using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using UnityAgent.Backend.Agent;
using UnityAgent.Backend.Conversation;
using UnityAgent.Backend.Core;
using UnityAgent.Backend.Security;

namespace UnityAgentFrontend.Api;

/// <summary>
/// 유니티 에디터 채팅 창이 붙는 HTTP API입니다.
///
/// Blazor UI와 똑같은 AgentRunner를 공유합니다
///
/// AgentRunner.OnChatEvent는 멀티캐스트가 아닌 단일 델리게이트라, SSE가 연결되면
/// Blazor 페이지의 요청을 덮어씌움. 따라서 둘을 동시에 쓸수없다
/// (로컬 에디터 도구라 동시 사용 시나리오가 없어 이대로 둡니다.)
///
/// AI가 대부분을 작성하였다.
/// </summary>
public static class ChatApi
{
    /// <summary>답을 기다리는 권한 요청입니다. ToolUseId → 요청.</summary>
    private static readonly ConcurrentDictionary<string, ChatEvent.ToolPermissionRequest> Pending = new();

    public record SendRequest(string Text);
    public record PermissionResponse(string ToolUseId, string Decision);

    public static void MapChatApi(this WebApplication App)
    {
        // ── 헬스 체크 ──
        // 유니티가 "떠 있나 / 우리 뇌가 맞나 / PID가 뭔가"를 싸게 물어보는 곳.
        // Blazor GET / 은 무겁고 우리 것인지 구분이 안 돼서 따로 둔다.
        App.MapGet("/api/health", () =>
            Results.Ok(new { ok = true, name = "unityagent", pid = Environment.ProcessId }));

        // ── 프롬프트 전송 ──
        App.MapPost("/api/chat", async (SendRequest Req, AgentRunner Runner) =>
        {
            if (string.IsNullOrWhiteSpace(Req.Text))
                return Results.BadRequest(new { error = "text is empty" });

            await Runner.EnqueueMessage(new UserInput(Req.Text));
            return Results.Ok(new { ok = true });
        });

        // ── 턴 중단 ──
        // [유니티 작업] 유니티 채팅창의 정지 버튼이 부른다.
        //
        // 이게 없으면 정지가 UI에서만 돈다 — 화면은 멈춘 것처럼 보이는데 뇌는 계속 토큰을 쓴다.
        // AgentRunner.CancelCurrentTurn()이 Cts를 취소하면 AgentRunner의
        // catch(OperationCanceledException)이 Conversation.CancelSpan()을 불러
        // 히스토리를 봉합하므로(결과 없는 tool_use 채우기 + 역할 교대 복구),
        // 중단 직후에 다음 메시지를 보내도 400이 나지 않는다.
        //
        // 돌릴 턴이 없을 때 불려도 무해하도록 항상 ok를 준다 — UI가 상태를 정확히 알기 어렵고,
        // 늦게 눌린 정지 때문에 에러 배너가 뜨는 게 더 나쁘다.
        App.MapPost("/api/cancel", (AgentRunner Runner) =>
        {
            Runner.CancelCurrentTurn();
            return Results.Ok(new { ok = true });
        });

        // ── 도구 권한 응답 ──
        // AgentLoop이 TaskCompletionSource에서 멈춰 있으므로, 답이 와야 루프가 풀린다.
        App.MapPost("/api/permission", (PermissionResponse Res) =>
        {
            if (!Pending.TryRemove(Res.ToolUseId, out ChatEvent.ToolPermissionRequest? Req))
                return Results.NotFound(new { error = "unknown tool use id" });

            if (!Enum.TryParse(Res.Decision, ignoreCase: true, out ToolPermission Decision))
                return Results.BadRequest(new { error = "bad decision: " + Res.Decision });

            Req.Tcs.TrySetResult(Decision);
            return Results.Ok(new { ok = true });
        });

        // ── 이벤트 스트림 (SSE) ──
        App.MapGet("/api/events", async (HttpContext Ctx, AgentRunner Runner, CancellationToken Ct) =>
        {
            Ctx.Response.Headers.ContentType = "text/event-stream";
            Ctx.Response.Headers.CacheControl = "no-cache";
            // 프록시/버퍼링이 끼면 스트리밍이 뭉쳐서 온다.
            Ctx.Response.Headers["X-Accel-Buffering"] = "no";

            Channel<string> Queue = Channel.CreateUnbounded<string>();

            Runner.OnChatEvent = Evt =>
            {
                // 권한 요청은 TCS를 들고 있어야 나중에 응답을 꽂을 수 있다.
                if (Evt is ChatEvent.ToolPermissionRequest Req)
                    Pending[Req.ToolUseId] = Req;

                if (ToDto(Evt) is { } Dto)
                    Queue.Writer.TryWrite(JsonSerializer.Serialize(Dto));

                return Task.CompletedTask;
            };

            try
            {
                await foreach (string Json in Queue.Reader.ReadAllAsync(Ct))
                {
                    await Ctx.Response.WriteAsync($"data: {Json}\n\n", Encoding.UTF8, Ct);
                    await Ctx.Response.Body.FlushAsync(Ct);
                }
            }
            catch (OperationCanceledException)
            {
                // 클라이언트가 끊음 — 정상 종료 경로다.
            }
            finally
            {
                // 내 구독이 아직 살아 있을 때만 뗀다 (다른 클라이언트가 이미 덮었을 수 있음).
                Runner.OnChatEvent = null;
            }
        });
    }

    /// <summary>도메인 ChatEvent를 유니티가 파싱할 JSON 모양으로 바꾼다.</summary>
    private static object? ToDto(ChatEvent Evt) => Evt switch
    {
        ChatEvent.Assistant E => new { type = "assistant", text = E.Content },
        ChatEvent.Thinking E => new { type = "thinking", text = E.Content },
        ChatEvent.ToolStart E => new { type = "tool_start", id = E.ToolUseId, name = E.Name, input = E.Input },
        ChatEvent.ToolEnd E => new { type = "tool_end", id = E.ToolUseId, name = E.Name, result = E.Result },
        ChatEvent.ToolPermissionRequest E => new { type = "permission", id = E.ToolUseId, name = E.ToolName, input = E.InputJson },
        ChatEvent.System E => new { type = "system", text = E.Content },
        ChatEvent.Fallback E => new { type = "fallback", text = E.Content },
        ChatEvent.Done => new { type = "done" },

        // User 이벤트는 유니티가 자기 입력을 이미 화면에 그렸으므로 되돌려 보내지 않는다.
        ChatEvent.User => null,
        _ => null
    };
}
