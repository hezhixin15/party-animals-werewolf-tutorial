/// <summary>靠近交互的统一接口：NPC、会议铃等都实现它。</summary>
public interface IInteractable
{
    /// <summary>目标名称（用于日志 / 调试）。</summary>
    string Label { get; }

    /// <summary>靠近时显示的操作提示，例如「按 F 与 5 号对话」。</summary>
    string KeyHint { get; }

    void SetHighlight(bool on);
    void OnInteract();
}
