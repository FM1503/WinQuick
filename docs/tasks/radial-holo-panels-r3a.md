# 任务书：R3a——皮肤面板第五形态卡 + 文案订正（radial-holo-panels-r3a）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-r3a.md
- 目标文件：src/WinQuick.App/Radial/SkinPanel.xaml.cs（数组+注释）、src/WinQuick.App/Radial/SkinPanel.xaml（hint 文案）、src/WinQuick.App/Radial/RingForm.cs（头注两处）
- 期望行为：皮肤面板形态区出现第五行「面板堆」（Tagline 由 RingForms 供给，选中态/切换链路复用既有 _apply(skinId, form)→RebuildForSkin 分流）；「四种形态共用角度区间」两处文字改为如实的两族描述。默认仍轮盘（配置不动）。
- 不做：动效/令牌（r3b）、探针改数（SkinProbe 实测无形态数写死）。
- 验收：下表，表外禁跑；面板堆真机手感=r3b publish 后用户实测。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 三处 Edit 落位 | 静态 | grep -c "RingForm.HoloPanels" src/WinQuick.App/Radial/SkinPanel.xaml.cs；grep -c "四种形态共用同一套角度区间" src/WinQuick.App/Radial/SkinPanel.xaml；grep -c "环形四形态" src/WinQuick.App/Radial/RingForm.cs | ≥1、0、≥1 | 5s |
| AC2 App 编译 0 error（含 XAML） | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 警告 0 错误 | 120s |
| AC3/AC4 Core 回归 | 单元 | dotnet test … --filter PanelLayout3DTests；… --filter PanelStackLayoutTests | 13 绿；7 绿 | 各 120s |