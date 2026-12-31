# MarkdownRenderX.Wpf 演示

欢迎使用 **MarkdownRenderX.Wpf** —— Avalonia 版 `MarkdownRenderX.Avalonia` 的 WPF 原生移植。
本页面覆盖组件支持的全部 Markdown 语法与扩展：*斜体*、**粗体**、~~删除线~~、==高亮==、++下划线++、H~2~O、X^2^。

> 引用块：行内公式 $E = mc^2$、行内代码 `dotnet run` 与 [链接](https://github.com/RYCBStudio/FluentAvalonia.MarkdownRenderer)。

---

## 列表

- 无序列表项一
- 无序列表项二
  - 嵌套子项 A
  - 嵌套子项 B
- 无序列表项三

1. 有序列表项一
2. 有序列表项二
3. 有序列表项三

## 代码块

```csharp
public static int Add(int a, int b)
{
    // TextMate 语法高亮
    return a + b;
}
```

```json
{
  "name": "MarkdownRenderX.Wpf",
  "version": "12.1.3.10",
  "extensions": ["KaTeX", "Emoji", "Mermaid"]
}
```

```bash
dotnet run --project MarkdownRenderX.Wpf.Demo -c Release
```

## 表格

| 功能 | 状态 | 说明 |
|:-----|:----:|-----:|
| 标题 / 列表 / 引用 | 支持 | 与 Avalonia 版布局一致 |
| 代码块高亮 | 支持 | AvalonEdit + TextMateSharp |
| GitHub 警告块 | 支持 | NOTE / TIP / IMPORTANT / WARNING / CAUTION |
| 数学公式 | 支持 | CSharpMath 原生矢量排版，无 WebView |
| Emoji 短码 | 支持 | gemoji + GitMoji 短码表 |
| Mermaid 图表 | 支持 | Mermaider 布局 + Svg.Skia 绘制 |

## 警告块（GitHub Alerts）

> [!NOTE]
> 这是一个 **NOTE** 提示块，用于补充说明。

> [!TIP]
> 这是一个 **TIP** 提示块，用于给出建议。

> [!IMPORTANT]
> 这是一个 **IMPORTANT** 提示块，包含关键信息。

> [!WARNING]
> 这是一个 **WARNING** 提示块，需要注意风险。

> [!CAUTION]
> 这是一个 **CAUTION** 提示块，提示严重后果。

## Emoji 短码

干杯 :beer:，庆祝 :tada:，点赞 :+1:，火花 :sparkles:，虫子 :bug:。
未知短码 :not_a_real_emoji: 保持原样，行内代码 `:beer:` 也不会被替换。

## 数学公式（KaTeX 扩展）

行内公式 $\frac{a}{b} + \sqrt{x}$ 与质能方程 $E = mc^2$。

块级公式：

$$\int_0^1 x^2 \, dx = \frac{1}{3}$$

多行对齐（`align` 环境，由兼容层改写）：

$$\begin{align} a^2 + b^2 &= c^2 \\ \frac{1}{2} + \frac{1}{3} &= \frac{5}{6} \end{align}$$

矩阵与分段函数：

$$\begin{pmatrix} a & b \\ c & d \end{pmatrix} \qquad f(x) = \begin{cases} x^2 & x \ge 0 \\ -x & x < 0 \end{cases}$$

求和与极限：

$$\sum_{i=1}^{n} i = \frac{n(n+1)}{2} \qquad \lim_{x \to 0} \frac{\sin x}{x} = 1$$

中文与宏定义：

$\newcommand{\R}{\mathbb{R}}$ 设 $x \in \R$，则 $\text{面积} = \pi r^2$。

## Mermaid 图表

```mermaid
flowchart LR
    A[开始] --> B{是否通过?}
    B -->|是| C[发布]
    B -->|否| D[回退]
    D --> A
```

```mermaid
sequenceDiagram
    participant 用户
    participant 应用
    participant 服务
    用户->>应用: 打开页面
    应用->>服务: 请求数据
    服务-->>应用: 返回结果
    应用-->>用户: 渲染内容
```
