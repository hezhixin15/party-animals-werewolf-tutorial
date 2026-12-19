using UnityEngine;

public enum Faction { Good, Killer, Neutral }
public enum Impression { Unknown, Trusted, Suspicious }

/// <summary>外观数据：只改颜色、耳型和配件显隐，不引入新美术资源。</summary>
[System.Serializable]
public struct AppearanceData
{
    public string id;
    public string label;
    public Color bodyColor;
    public Color earColor;
    public Vector3 earScale;
    public bool hasAccessory;
}

[System.Serializable]
public struct RoleData
{
    public string name;
    public string shortName;
    public Faction faction;
    public string skillType;
    public string skillEffect;
}

/// <summary>
/// 角色与外观的静态数据表（规则来源：Assets/Docs/狼人杀角色规则.md，24 个角色）。
/// 后续关卡只加数据，不改框架。
/// </summary>
public static class RoleDatabase
{
    public static readonly AppearanceData[] Appearances =
    {
        new AppearanceData { id = "App_Player", label = "自己",
            bodyColor = new Color(0.94f, 0.78f, 0.58f), earColor = new Color(0.66f, 0.44f, 0.29f),
            earScale = new Vector3(0.34f, 0.34f, 0.30f), hasAccessory = false },
        new AppearanceData { id = "App_1", label = "1 号",
            bodyColor = new Color(0.56f, 0.83f, 0.63f), earColor = new Color(0.24f, 0.48f, 0.35f),
            earScale = new Vector3(0.34f, 0.34f, 0.30f), hasAccessory = false },
        new AppearanceData { id = "App_2", label = "2 号",
            bodyColor = new Color(0.95f, 0.65f, 0.65f), earColor = new Color(0.61f, 0.29f, 0.29f),
            earScale = new Vector3(0.45f, 0.28f, 0.30f), hasAccessory = true },
        new AppearanceData { id = "App_3", label = "3 号",
            bodyColor = new Color(0.66f, 0.78f, 0.94f), earColor = new Color(0.29f, 0.42f, 0.61f),
            earScale = new Vector3(0.30f, 0.50f, 0.30f), hasAccessory = false },
        new AppearanceData { id = "App_4", label = "4 号",
            bodyColor = new Color(0.91f, 0.83f, 0.56f), earColor = new Color(0.55f, 0.45f, 0.20f),
            earScale = new Vector3(0.34f, 0.34f, 0.30f), hasAccessory = true },
        new AppearanceData { id = "App_5", label = "5 号",
            bodyColor = new Color(0.78f, 0.65f, 0.91f), earColor = new Color(0.42f, 0.29f, 0.61f),
            earScale = new Vector3(0.45f, 0.28f, 0.30f), hasAccessory = false },
        new AppearanceData { id = "App_6", label = "6 号",
            bodyColor = new Color(0.62f, 0.88f, 0.88f), earColor = new Color(0.24f, 0.48f, 0.48f),
            earScale = new Vector3(0.30f, 0.50f, 0.30f), hasAccessory = true }
    };

    public static readonly RoleData[] Roles =
    {
        new RoleData { name = "普通良民", shortName = "普良", faction = Faction.Good, skillType = "无技能",
            skillEffect = "带领好人阵营获胜：结合发言、线索和位置信息推理出杀手或中立，会议结束前投票或弃票。" },
        new RoleData { name = "主播侠", shortName = "主播", faction = Faction.Good, skillType = "被动技能",
            skillEffect = "死亡后好人屏幕右下角出现主播死亡提示，杀手和中立看不到（被食肉动物吞入或专业杀手击杀时无提示）。" },
        new RoleData { name = "尖叫侠", shortName = "尖叫", faction = Faction.Good, skillType = "被动技能",
            skillEffect = "被击杀后强制拉起会议（被吞入、专业杀手或炸弹杀手击杀时不会强制拉会）。" },
        new RoleData { name = "保安侠", shortName = "保安", faction = Faction.Good, skillType = "主动技能",
            skillEffect = "出刀击杀怀疑对象；误刀好人则自己死亡，出刀后进入冷却。" },
        new RoleData { name = "单刀侠", shortName = "单刀", faction = Faction.Good, skillType = "主动技能",
            skillEffect = "整局一次出刀机会，误刀好人不会死亡。" },
        new RoleData { name = "狼外婆侠", shortName = "狼外", faction = Faction.Good, skillType = "被动技能",
            skillEffect = "杀手视角中头上显示「狼角」，潜伏在杀手之中向好人传递线索。" },
        new RoleData { name = "复仇侠", shortName = "复仇", faction = Faction.Good, skillType = "被动技能",
            skillEffect = "附近有人死亡时屏幕右下角出现带倒计时的「复仇刀」，可选择出刀或不出刀。" },
        new RoleData { name = "花生侠", shortName = "花生、闻", faction = Faction.Good, skillType = "主动技能",
            skillEffect = "靠近怀疑的玩家按 V 调查，屏幕下方提示「有嫌疑 / 没嫌疑」；查出嫌疑后可把消息告诉其他好人。" },
        new RoleData { name = "大耳侠", shortName = "大耳", faction = Faction.Good, skillType = "被动技能",
            skillEffect = "地图约 2/4 区域内能听到其他玩家说话，听音范围比其他角色更远。" },
        new RoleData { name = "工程侠", shortName = "工程、管道侠", faction = Faction.Good, skillType = "主动技能",
            skillEffect = "按 Tab 看井盖地图；靠近井盖钻入活动，有停留时限，离开后进入冷却。" },
        new RoleData { name = "法医侠", shortName = "法医", faction = Faction.Good, skillType = "被动技能",
            skillEffect = "存活时有人发现尸体拉会，屏幕下方出现凶手线索（被炸弹炸死无尸体、无线索）。" },
        new RoleData { name = "雷达侠", shortName = "雷达", faction = Faction.Good, skillType = "主动技能",
            skillEffect = "按 V 开启手持设备查看全图玩家位置；收起后小地图只显示当前区域一小部分。" },
        new RoleData { name = "普通杀手", shortName = "普杀", faction = Faction.Killer, skillType = "被动技能（管道能力）",
            skillEffect = "按 Tab 看到井盖位置，靠近井盖长按 F 进入井盖，无时间限制。" },
        new RoleData { name = "隐身杀手", shortName = "隐身", faction = Faction.Killer, skillType = "主动技能",
            skillEffect = "按 C 隐身一段时间，隐身期间按 V 击杀；仍可与门互动，也仍会被撞到。" },
        new RoleData { name = "专业杀手", shortName = "专杀", faction = Faction.Killer, skillType = "被动技能",
            skillEffect = "击杀的玩家好人看不到尸体，好人踩到尸体才强制拉会；击杀无声音。" },
        new RoleData { name = "变脸杀手", shortName = "变脸", faction = Faction.Killer, skillType = "主动技能",
            skillEffect = "靠近任意一名玩家按 C 复制对方的装扮，再按一次 C 即可变成对方的样子。" },
        new RoleData { name = "谜语杀手", shortName = "谜语", faction = Faction.Killer, skillType = "被动技能（会议狙击）",
            skillEffect = "会议期间狙击并猜测目标身份：猜中目标死亡，猜错自己死亡；不能选普通良民。" },
        new RoleData { name = "狂战杀手", shortName = "狂战", faction = Faction.Killer, skillType = "无技能，有特殊加成",
            skillEffect = "出刀更快；屏幕上方显示倒计时，倒计时结束前未击杀玩家会被饿死。" },
        new RoleData { name = "静静杀手", shortName = "静静", faction = Faction.Killer, skillType = "主动技能",
            skillEffect = "靠近一名玩家按 C，使其在下一场会议中被强制静音，会议结束后解除。" },
        new RoleData { name = "炸弹杀手", shortName = "炸弹", faction = Faction.Killer, skillType = "无刀，炸弹机制",
            skillEffect = "靠近玩家安放炸弹；倒计时结束前按鼠标左键抓住另一名玩家把炸弹传过去。" },
        new RoleData { name = "阿呆", shortName = "呆", faction = Faction.Neutral, skillType = "无技能",
            skillEffect = "避免被刀或狙杀，并尽量让好人在会议中把自己票出去；被票出即获胜。" },
        new RoleData { name = "死神", shortName = "无简称", faction = Faction.Neutral, skillType = "有刀",
            skillEffect = "可以击杀任何玩家；猎杀时刻存活到结束即可获胜。" },
        new RoleData { name = "食肉动物", shortName = "食肉", faction = Faction.Neutral, skillType = "吞噬能力",
            skillEffect = "靠近玩家按 V 将其吞入腹中；存活到猎杀时刻结束即可获胜。" },
        new RoleData { name = "哈卡", shortName = "无简称", faction = Faction.Neutral, skillType = "主动技能",
            skillEffect = "靠近玩家按 V 感染，被感染者身上冒绿色烟雾（仅哈卡可见）；感染所有人获胜，开会时强制消毒。" }
    };

    public static AppearanceData GetAppearance(string id)
    {
        foreach (var a in Appearances) if (a.id == id) return a;
        return Appearances[0];
    }

    public static string GetAppearanceLabel(string id)
    {
        foreach (var a in Appearances)
        {
            if (a.id == id)
            {
                if (a.label == "自己") return Loc.T("自己");
                if (a.label.EndsWith(" 号")) return Loc.Player(a.label);
                return Loc.T(a.label);
            }
        }
        return Loc.T("未知");
    }

    /// <summary>按中文原名或本地化后的名字查找角色，返回本地化副本（faction 等逻辑字段不受影响）。</summary>
    public static RoleData GetRole(string name)
    {
        foreach (var r in Roles)
        {
            if (r.name == name || Loc.T(r.name) == name) return Loc.LocalizeRole(r);
        }
        return Loc.LocalizeRole(Roles[0]);
    }

    public static string FactionLabel(Faction f)
    {
        if (f == Faction.Good) return Loc.T("良民（好人）");
        if (f == Faction.Killer) return Loc.T("杀手（坏人）");
        return Loc.T("中立");
    }
}
