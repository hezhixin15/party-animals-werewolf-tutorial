using UnityEngine;

/// <summary>统一靠近检测：radius 内最近的可交互物高亮并作为按键目标。</summary>
[DisallowMultipleComponent]
public class InteractDetector : MonoBehaviour
{
    public float radius = 2f;

    public IInteractable CurrentTarget { get; private set; }

    private readonly System.Collections.Generic.List<IInteractable> cache =
        new System.Collections.Generic.List<IInteractable>();
    private float nextRefresh;

    private void Start()
    {
        Refresh();
    }

    private void Update()
    {
        if (Time.time >= nextRefresh)
        {
            Refresh();
            nextRefresh = Time.time + 0.4f;
        }

        IInteractable best = null;
        float bestSq = radius * radius;
        foreach (var item in cache)
        {
            var comp = item as Component;
            if (comp == null || !comp.gameObject.activeInHierarchy) continue;
            float sq = (comp.transform.position - transform.position).sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                best = item;
            }
        }

        if (best == CurrentTarget) return;
        if (CurrentTarget != null) CurrentTarget.SetHighlight(false);
        if (best != null) best.SetHighlight(true);
        CurrentTarget = best;
    }

    /// <summary>立即重新扫描场景里的可交互物（测试或切关卡后调用）。</summary>
    public void Refresh()
    {
        cache.Clear();
        foreach (var mb in FindObjectsOfType<MonoBehaviour>())
        {
            var item = mb as IInteractable;
            if (item != null) cache.Add(item);
        }
    }
}
