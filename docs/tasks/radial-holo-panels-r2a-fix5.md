# 任务书：r2a-fix5——注释去手抄数字，改纯公式链（radial-holo-panels-r2a-fix5）

- 依据：docs/changes/radial-holo-panels-r2a-fix4.review-report.json P1×2（TR.Y/Δy 中间值失真、「~14.4pt」不实）、P2（根因节空行口径）
- 目标文件：tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs（两处注释块；断言行零触碰）；docs/changes/radial-holo-panels-r2a-fix5.md 内附复算脚本核对
- 期望行为：注释只含公式（sR=900/(900+160·sin14°)、TR.Y=300−158·sR、t=81/316、Δy=316·sR、行心=TR.Y+t·Δy=300−77·sR、缘点=300−94·s），终值以断言为准；复算脚本输出与容差自洽（行心 226.1751∈226.175±0.01）。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 手抄小数清零 | 静态 | grep -c "201.776\|209.876\|148.5154\|302.9693\|14.4pt" tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | 0 | 5s |
| AC2 计划层 7 案全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo | 失败 0 通过 7 | 120s |
| AC3 公式链复算自证 | 静态 | node -e "const sR=900/(900+160*Math.sin(14*Math.PI/180)),sL=900/(900-160*Math.sin(14*Math.PI/180));console.log((300-158*sR).toFixed(4),(316*sR).toFixed(4),(300-77*sR).toFixed(4),(300-94*sL).toFixed(4),(300-94*sR).toFixed(4))" | 148.5151 302.9698 226.1751 201.7755 209.8761 | 5s |