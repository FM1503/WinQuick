# 任务书：linkage fix2——重建被裸竖线截断的 drawBandCommon（radial-holo-panels-linkage-fix2）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-linkage-fix2.md
- 目标文件：preview/holo-panels-preview.html（不动其它；不编译产品、不 publish）
- 背景：linkage 序号 8 单元格内 || 未转义 → compile-change 解析从裸竖线截断 → 295..297 行只剩分发器开头三行，页 SyntaxError。fix1 的序号 5 已示范 \| 转义有效。教训入档：变更表「新内容」里所有 ASCII 竖线必须 \|，编译器对多余尾单元格静默丢弃、不报错。
- 期望行为：drawBandCommon 完整重建（q2/q3 返回、q1 尖角、q4 漏斗、q5 血缘色标、q6 卯榫凸舌）；页恢复运行；selfCheck 全绿（含 q 系四行）；exit 0。
- 验收：下表，表外禁跑；禁止截图/观感判断。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix2.md \| python - | [compile-change] OK: 1 patches applied | 10s |
| AC2 页恢复且自检全绿 | 集成 | node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html | 自检段约 18 行全 ✅（含 q1/q4/q5/q6 逐档出字、q2 阴影=三层偏移四边形、q3 生长插值端点恒等、关联标示渲染无脚本错误）、结论全部通过、exit 0 | 30s |