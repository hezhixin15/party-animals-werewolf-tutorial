using UnityEngine;

/// <summary>把外观数据应用到 10 个基础体拼出的角色上。</summary>
[DisallowMultipleComponent]
public class AppearanceSystem : MonoBehaviour
{
    public string appearanceId = "App_Player";

    private string appliedId;
    private Renderer[] bodyRenderers;
    private Renderer[] earRenderers;
    private Transform[] ears;
    private GameObject accessory;
    private Renderer accessoryRenderer;

    /// <summary>当前已经生效的外观 ID，NPC 认知表认的就是它。</summary>
    public string AppearanceId { get { return appliedId; } }
    public string ConfiguredId { get { return appearanceId; } }

    private void Awake()
    {
        CacheParts();
        Apply();
    }

    private void CacheParts()
    {
        var body = transform.Find("Body");
        var head = transform.Find("Head");
        var earL = transform.Find("Ear_L");
        var earR = transform.Find("Ear_R");
        accessory = transform.Find("Accessory") != null ? transform.Find("Accessory").gameObject : null;

        bodyRenderers = new Renderer[]
        {
            body != null ? body.GetComponent<Renderer>() : null,
            head != null ? head.GetComponent<Renderer>() : null
        };
        earRenderers = new Renderer[]
        {
            earL != null ? earL.GetComponent<Renderer>() : null,
            earR != null ? earR.GetComponent<Renderer>() : null
        };
        ears = new Transform[] { earL, earR };
        if (accessory != null) accessoryRenderer = accessory.GetComponent<Renderer>();
    }

    public void SetAppearance(string id)
    {
        appearanceId = id;
        Apply();
    }

    private void Apply()
    {
        AppearanceData data = RoleDatabase.GetAppearance(appearanceId);
        foreach (var r in bodyRenderers)
            if (r != null) r.material.color = data.bodyColor;
        foreach (var r in earRenderers)
            if (r != null) r.material.color = data.earColor;
        foreach (var e in ears)
            if (e != null) e.localScale = data.earScale;
        if (accessory != null)
        {
            accessory.SetActive(data.hasAccessory);
            if (data.hasAccessory && accessoryRenderer != null) accessoryRenderer.material.color = data.earColor;
        }
        appliedId = data.id;
    }
}
