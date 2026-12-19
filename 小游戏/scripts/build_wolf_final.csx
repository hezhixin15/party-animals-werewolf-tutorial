// 狼人杀教学演示 · 最终场景配置（编辑器脚本）
// 用法：在团结编辑器内依次执行：
//   return WolfSceneSetup.RebuildFont();      // 需要重建中文字体时
//   return WolfSceneSetup.ExtendCorridor();   // 加长中间折返段（4m -> 14m）并同步地板/墙/刷新点/路点/会议铃
//   return WolfSceneSetup.BuildScene();       // 配置玩家 / 相机 / NPC / 会议铃组件 / 导演组件
// 逻辑在 Assets/Editor/WolfSceneSetup.cs 里，方便复现和回滚。
return WolfSceneSetup.BuildScene();
