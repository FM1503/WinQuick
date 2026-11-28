# 任务书：linkage fix4——q3 落定遮挡/鬼影修复 + 空行与哨兵清理（radial-holo-panels-linkage-fix4）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-linkage-fix4.md；链审：docs/changes/radial-holo-panels-linkage.review-report.json（P1×2）
- 目标文件：preview/holo-panels-preview.html、preview/_verify.mjs（不编译产品、不 publish）
- 期望行为：q3 生长落定后子行可悬停高亮、可点击（本体插回 .cchild 之前）；hideChild/换档/重渲染即废在途动画（morphGen 代际令牌），无鬼影本体；四处 <NL> 空行清除；_verify 对「(页面没有 selfcheck 元素)」判红。
- 验收：下表，表外禁跑；q3 交互回归以「morphChildPoly done 的 insertBefore 在位 + 链审复跑 _verify 全绿」为机判下限，主观手感归用户（AGENTS.md §1）。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix4.md \| python - | [compile-change] OK: 5 patches applied | 10s |
| AC2 页仍全绿 | 集成 | node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html | 16 行全 ✅、结论全部通过、exit 0 | 30s |
| AC3 q3 实操回归 | 用户 | 浏览器打开→切 q3 等落定→悬停/点击子项；收起再展开 | 子行可交互、无鬼影本体 | 用户侧 |