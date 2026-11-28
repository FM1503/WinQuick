# 任务书：linkage fix3——补回 hideChild else 分支的闭合括号（radial-holo-panels-linkage-fix3）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-linkage-fix3.md
- 目标文件：preview/holo-panels-preview.html（单行修复；不编译产品、不 publish）
- 背景：fix1 序号 4 新内容漏写行尾 `}`，hideChild 亏一个右括号（解析器二分：EOF depth 1、最后平衡点=hideChild 行）；本轮补回，使页恢复运行。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix3.md \| python - | [compile-change] OK: 1 patches applied | 10s |
| AC2 页恢复且自检全绿 | 集成 | node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html | 自检段约 18 行全 ✅（含 q1/q4/q5/q6 逐档出字、q2 阴影=三层偏移四边形、q3 生长插值端点恒等、关联标示渲染无脚本错误）、结论全部通过、exit 0 | 30s |