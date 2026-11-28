---
slug: radial-holo-panels-r2c-c1a1
tier: M
status: approved
date: 2026-11-24
changed-files: src/WinQuick.App/Radial/RingForm.cs, src/WinQuick.App/Radial/HoloPanelView.cs
review: quick
---

# 变更单（M）：R2c-c1a1——HoloPanels 注册 + MenuIndex 索引映射（规格 docs/specs/radial-holo-panels.md §2-3 拍板行，approved）

## 背景
RadialWindow 上层以 ItemActivated(IReadOnlyList<int>) 的**原菜单索引链**解析动作（StepsToRing1=[i]、StepsToRing2=[父,子]）；HoloPanelView 的 _main/_quick 是拆分后列表，行号≠menu.Items 原索引——不补映射，快捷盘启动会错项。索引映射为决策层侦察发现的设计缺口（R2b 规格范围外），本单补齐。Edit 模式（fix 类小改统一模式，理由见 r2a-fix4 根因节）。

## 改动清单表（9 处 Edit；old_string 逐字给全，先 grep 确认唯一）

| 序号 | 文件 | 旧（整块，\n 为换行） | 新（整块） |
|---|---|---|---|
| 1 | src/WinQuick.App/Radial/RingForm.cs | `    /// <summary>刻度盘：楔形让出外圈，外圈画 60 条刻度并有一根指向悬停项的指针。</summary>\n    Dial,\n}` | `    /// <summary>刻度盘：楔形让出外圈，外圈画 60 条刻度并有一根指向悬停项的指针。</summary>\n    Dial,\n\n    /// <summary>\n    /// 全息面板堆（docs/specs/radial-holo-panels.md）：矩形斜倾悬浮面板替代扇区环。\n    /// 第一个「非环形」形态——几何/命中/布局全走 HoloPanelView 独立路径，\n    /// 本枚举项只是形态体系的分流键，Metrics 的扇区参数它一项都不消费。\n    /// </summary>\n    HoloPanels,\n}` |
| 2 | src/WinQuick.App/Radial/RingForm.cs | `        "dial" => RingForm.Dial,` | `        "dial" => RingForm.Dial,\n        "holopanels" => RingForm.HoloPanels,` |
| 3 | src/WinQuick.App/Radial/RingForm.cs | `        RingForm.Dial => "dial",` | `        RingForm.Dial => "dial",\n        RingForm.HoloPanels => "holopanels",` |
| 4 | src/WinQuick.App/Radial/RingForm.cs | `        RingForm.Dial => "刻度盘",` | `        RingForm.Dial => "刻度盘",\n        RingForm.HoloPanels => "面板堆",` |
| 5 | src/WinQuick.App/Radial/RingForm.cs | `        RingForm.Dial => "外圈 60 刻度 + 指针指向悬停项",` | `        RingForm.Dial => "外圈 60 刻度 + 指针指向悬停项",\n        RingForm.HoloPanels => "SAO 式悬浮面板堆：矩形斜倾面板分层展开",` |
| 6 | src/WinQuick.App/Radial/RingForm.cs | `        RingForm.Dial => (deadZone, ring1Outer * 0.88, 0, baseGap),` | `        RingForm.Dial => (deadZone, ring1Outer * 0.88, 0, baseGap),\n        RingForm.HoloPanels => (deadZone, ring1Outer, 0, baseGap), // 面板堆不消费扇区参数：给默认值仅为让 Metrics 保持全函数（分流实体在 HoloPanelView）` |
| 7 | src/WinQuick.App/Radial/HoloPanelView.cs | `    private readonly List<MenuItemSpec> _main = [];\n    private readonly List<MenuItemSpec> _quick = [];` | `    private readonly List<MenuItemSpec> _main = [];\n    private readonly List<MenuItemSpec> _quick = [];\n    // 原 menu.Items 索引：启动链 payload=[原索引(,子索引)] 由上层按索引树解析动作；\n    // 拆分列表的行号≠原索引（快捷盘尤甚），映射必须在这里、渲染层不带语义（r2c-c1a1）\n    private readonly List<int> _mainIdx = [];\n    private readonly List<int> _quickIdx = [];` |
| 8 | src/WinQuick.App/Radial/HoloPanelView.cs | `        foreach (var item in menu.Items)\n        {\n            if (item.Children.Count > 0)\n                _main.Add(item);\n            else\n                _quick.Add(item);\n        }` | `        for (var i = 0; i < menu.Items.Count; i++)\n        {\n            var item = menu.Items[i];\n            if (item.Children.Count > 0)\n            {\n                _main.Add(item);\n                _mainIdx.Add(i);\n            }\n            else\n            {\n                _quick.Add(item);\n                _quickIdx.Add(i);\n            }\n        }` |
| 9 | src/WinQuick.App/Radial/HoloPanelView.cs | `    public int QuickItemCount => _quick.Count;` | `    public int QuickItemCount => _quick.Count;\n\n    /// <summary>面上第 i 条目回 menu.Items 的原索引（Child 面=子项在组内索引，不需映射）。</summary>\n    public int MenuIndex(PanelFace face, int i) => face switch\n    {\n        PanelFace.Main => _mainIdx[i],\n        PanelFace.Quick => _quickIdx[i],\n        _ => throw new ArgumentOutOfRangeException(nameof(i)),\n    };` |

- 为什么：第五形态注册键 + 启动链索引正确性（错一项=启动错程序，用户实测前必须由索引映射消灭）。
- 影响面：Parse 未识别值仍落 Pie（安全垫不动）；面板堆形态尚未接线（c1a-2），本单后行为零变化。
- 回滚方式：Edit 反操作（表中新旧两列互换），改动点唯一。

## 验证

（timeout ≤120000ms；仅以下串联，表外禁跑）

```bash
grep -c "HoloPanels" src/WinQuick.App/Radial/RingForm.cs && grep -c "_mainIdx" src/WinQuick.App/Radial/HoloPanelView.cs && dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo
```