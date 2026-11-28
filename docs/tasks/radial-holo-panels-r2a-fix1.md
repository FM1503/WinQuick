# 任务书：r2a-fix1——补交 PanelStackLayoutTests.cs（radial-holo-panels-r2a-fix1）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-r2a-fix1.md
- 背景：r2a 轮 worker 转录遗漏——落盘变更单缺序号 7 行（<NEWFILE> 测试文件行），导致计划层源文件已交付、其回归锁缺失；expect_after FAIL 属应用后中断，无重复应用风险。本轮补交，并在执行序里前置「行数一致性校验」防再漏。
- 目标文件：新建 tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs（唯一交付物；其余文件零改动）。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC0 落盘变更单自校验 | 静态 | grep -c "^| 1 |.*<NEWFILE>" docs/changes/radial-holo-panels-r2a-fix1.md 与 grep -c "<NEWFILE>" docs/changes/radial-holo-panels-r2a-fix1.md | ^| 1 | 开头表行含 <NEWFILE> = 1 且全文件 <NEWFILE> = 1（第 1 步措辞修正后正文不再含字面） | 5s |
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a-fix1.md \| python - | [compile-change] OK: 1 patches applied | 10s |
| AC2 交付文件完整性 | 静态 | wc -l tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs 与 grep -c "\\[Fact\\]" 同文件 | >80 且 =7 | 5s |
| AC3 新单测全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo | 失败 0、通过 7 | 120s |
| AC4 既有回归锁不受影响 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo | 失败 0、通过 13 | 120s |