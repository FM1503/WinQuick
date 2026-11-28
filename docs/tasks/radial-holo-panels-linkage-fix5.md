# 任务书：linkage fix5——q3 落定 z 序死代码修复 + 代际令牌补全 + 可失败 z 序断言（radial-holo-panels-linkage-fix5）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-linkage-fix5.md；复审依据 docs/changes/radial-holo-panels-linkage-fix4.review-report.json（fail）
- 目标文件：preview/holo-panels-preview.html（不动产品代码、不编译、不 publish）
- 期望行为：q3 生长落定后本体真的插到首个子行命中层之前（查询时机移进 done 时刻，独立成 placeBodyUnderRows 纯函数）；morphGen 在 renderChildFlat 与 rebuild 两个重渲染入口也作废在途动画（换档到非 q3/切现状轮盘/重渲染不再出鬼影）；593/738 两处块内空行净删；selfCheck 新增可失败断言「q3 落定 z 序」。
- 口径更正：fix4 轮空行「清除三处」实为位移两处+净删一处，本轮全部净删并计数入档。
- 验收：下表，表外禁跑；q3 端到端手感归用户（AGENTS.md §1）。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix5.md \| python - | [compile-change] OK: 6 patches applied | 10s |
| AC2 页全绿且含 z 序断言 | 集成 | node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html | 17 行全 ✅（新增「q3 落定 z 序：本体插到首个子行命中层之前」）、exit 0 | 30s |
| AC3 q3 实操回归 | 用户 | 切 q3→等落定→悬停/点击子项；换档到 q2、切现状轮盘、Esc 收起各一次 | 子行可交互、任一取消路径后无鬼影本体 | 用户侧 |