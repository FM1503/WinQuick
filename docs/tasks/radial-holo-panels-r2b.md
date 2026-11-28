# 任务书：R2b——HoloPanelView 渲染层（radial-holo-panels-r2b）

- 规格：docs/specs/radial-holo-panels.md（approved；§2-2 偏差登记：独立呈现路径+顶层分流）
- 目标文件：新建 src/WinQuick.App/Radial/HoloPanelView.cs（唯一交付；未被引用属预期，R2c 接线）
- 期望行为：消费 PanelStackPlanBuilder/PanelStackHit/PanelLayout3D（全单位系 860×600、视图侧乘 scale=窗口高/600）；M4 白金常量表逐值对照原型 --m4 变量并注明 R3 令牌化；子盘 OpenChild/CloseChild 重建档（≤30 元素整建、禁每帧重建）；命中 HitTest 逆变换回单位系交计划层——渲染不做任何几何判断。
- 无 Effect/无连接线/编辑态零接入（spec §2-5 后续单；三条红线写在类注释里防「顺手改进」）。
- 验收：下表，表外禁跑。观感与交互在 R2c 前无从实测——用户实测点在 R3 publish 后。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC0 落盘自校验 | 静态 | grep -c "^\\| 1 \\|" 与 grep -c "class HoloPanelView" docs/changes/radial-holo-panels-r2b.md；grep -c "&lt;NEWFILE&gt;" 同文件；wc -c | 1、1、1、>9000 | 5s |
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2b.md \\| python - | [compile-change] OK: 1 patches applied | 10s |
| AC2 App 编译 0 error | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 已成功生成、0 个错误 | 120s |