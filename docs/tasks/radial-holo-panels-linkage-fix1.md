# 任务书：linkage 轮修复（radial-holo-panels-linkage-fix1）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-linkage-fix1.md
- 目标文件：preview/holo-panels-preview.html、preview/_verify.mjs（均原型工具面；不动产品代码、不编译、不 publish）
- 背景：linkage 变更表序号 1 旧块行数算短一行（漏了块末的 const el 行），补丁后出现重复 const el → 整页脚本 SyntaxError 死亡；band6 轮 reviewer P1-2（假绿：_verify 判红词不含本页 ❌/不达标/空文本）与 P2-3（hideChild flat 分支不清 bandsvg）同轮堵上。
- 期望行为：页恢复可运行；q 系 selfCheck 逐档出字且单档抛错只标红该档不中止全检；收起子盘/切现状轮盘后 bandsvg 无残留；_verify 遇空自检文本或 ❌/不达标 判红并 exit 1。
- 验收标准：下表；表外测试禁止执行；禁止截图/观感判断（AGENTS.md §1/§2）。

## 验收测试计划（五列表，表外禁跑）

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix1.md \| python - | [compile-change] OK: 5 patches applied | 10s |
| AC2 页恢复且自检全绿 | 集成 | node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html | 自检段列出全部断言行（约 18 行）全 ✅、含 q 系四行、结论「全部通过」、exit 0 | 30s |
| AC3 观感挑选 | 用户 | 浏览器打开原型逐档对比 q1..q6 | 用户定档 | 用户侧 |