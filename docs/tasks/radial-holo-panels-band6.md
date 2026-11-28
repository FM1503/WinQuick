# 任务书：全息面板堆原型·子盘连接线六档候选（radial-holo-panels-band6）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-band6.md
- 目标文件：preview/holo-panels-preview.html（唯一代码文件；不改产品代码、不编译、不 publish）
- 背景：用户批评现状蓝色连接线「设计意图不明」——三支光路（主线+两翼）语义混淆。本轮把它拆成六档语法纯净的候选（c0 现状对照/c1 单线+箭头·默认/c2 光带/c3 曲线引线/c4 相邻无连线/c5 贴角括号+单线），☰ 浮层新增「连接样式」组供用户实操挑定（AGENTS.md §3.5 观感硬流程）。
- 期望行为：悬停分组展开子盘即绘当前档连接线；换档即时无缝重画（不重建整盘）；flat 与 css 两版渲染共用同一分发器；页内 selfCheck 新增两条六档断言。
- 验收标准：见下表；表外测试禁止执行（dev-sop 测试纪律 + AGENTS.md §2 只跑改动点）。
- 禁止：启动产品、截图自查、观感判断（AGENTS.md §1 视觉与手感全部归用户）。

## 验收测试计划（五列表，表外禁跑）

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 变更表编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-band6.md \| python - | [compile-change] OK: 7 patches applied | 10s |
| AC2 原型页逻辑自检 | 集成 | node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html | 全绿，含「六档连接线逐档出字」「六档渲染无脚本错误」两行 | 30s |
| AC3 观感挑选 | 用户 | 浏览器双击打开原型→悬停任意分组→☰ 连接样式逐档对比 | 用户选定一档 | 用户侧 |