# 任务书：全息面板堆原型·关联标示六档候选（radial-holo-panels-linkage）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-linkage.md；前轮：docs/changes/radial-holo-panels-band6.md
- 目标文件：preview/holo-panels-preview.html（唯一代码文件；不动产品代码、不编译、不 publish）
- 背景：band6 轮 c1..c5 线条族被用户整体否决（「都不行，不一定要用线条」）。本轮按调研换 q 系六档：q1 气泡尖角（Bootstrap/Radix 官方实锤）、q2 相邻堆叠+投影（MS 官方菜单文档=相邻级联无连接线；Material 高程社区级）、q3 连通生长动画（Fluent/Material 官方页抓取失败→通识级；仅预计算版实现，CSS 版回退翻出）、q4 漏斗光流（桑基通识+spec Q3）、q5 血缘标题（面包屑惯例，社区级）、q6 卯榫凸舌（标签插接隐喻，社区级）。q2/q3/q5 完全无连线。
- 期望行为：☰「关联标示」组（复用 data-k="band"）六档可切、默认 q1；子盘展开时换档即时重画（q3 换档即重播生长）；子盘间距按档变化（childGap：q2=-10 叠压/q1=26/q6=18/其余 40）；selfCheck 换成 q 系四条断言。
- 验收标准：下表；表外测试禁止执行。
- 禁止：启动产品、截图、观感判断（AGENTS.md §1/§2）。

## 验收测试计划（五列表，表外禁跑）

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 变更表编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage.md \| python - | [compile-change] OK: 10 patches applied | 10s |
| AC2 原型页逻辑自检 | 集成 | node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html | 全绿，含「q1/q4/q5/q6 逐档出字」「q2 阴影=三层偏移四边形」「q3 生长插值端点恒等」「关联标示渲染无脚本错误」 | 30s |
| AC3 观感挑选 | 用户 | 浏览器打开原型→悬停分组→☰ 关联标示逐档对比 | 用户选定一档 | 用户侧 |