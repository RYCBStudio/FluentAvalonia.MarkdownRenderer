using System;
using System.Collections.Generic;
using System.Text;

namespace MarkdownRenderX.Avalonia.KaTeX;

/// <summary>
///     把 CSharpMath 不支持的 LaTeX 命令改写为等价（或最接近）的可渲染形式。
///     <para>
///         映射表基于对 CSharpMath.Avalonia 1.0.0-pre.2 的逐条实测（385 条命令），
///         失败项共 122 条、118 个不同命令，全部在此覆盖。
///     </para>
/// </summary>
internal static class LaTeXCommandMapper
{
    /// <summary>命令改写规则</summary>
    private enum Rule
    {
        /// <summary>替换整个命令为固定文本</summary>
        Replace,

        /// <summary>删除命令名，保留第一个 { } 参数组的内容</summary>
        KeepContent,

        /// <summary>删除命令名，保留第二个 { } 参数组的内容</summary>
        KeepSecondArg,

        /// <summary>删除命令名与第一个 { }，保留第二个 { } 的内容</summary>
        KeepSecondArgOnly,

        /// <summary>把第一个 { } 包进指定命令，如 \textbf{x} -> \mathbf{x}</summary>
        WrapFirst,

        /// <summary>把第一个 { } 变成 \text{...}</summary>
        TextWrap,

        /// <summary>第二个参数作为上标：\overset{a}{b} -> b^{a}</summary>
        SecondArgSup,

        /// <summary>第二个参数作为下标：\underset{a}{b} -> b_{a}</summary>
        SecondArgSub,

        /// <summary>内容后保留上标：\overbrace{a}^{n} -> a^{n}</summary>
        ContentSup,

        /// <summary>内容后保留下标：\underbracket{a}_{n} -> a_{n}</summary>
        ContentSub,

        /// <summary>箭头命令带标签：\xrightarrow{a} -> \rightarrow^{a}</summary>
        ArrowLabel,

        /// <summary>取最后一个参数组作为分子、倒数第二作为分母</summary>
        GenFrac,

        /// <summary>取第一个参数组</summary>
        FirstArg,

        /// <summary>\textcolor{color}{text} -> \color{color}text</summary>
        Colorize,

        /// <summary>\pmod{n} -> (\mathrm{mod}\ n)</summary>
        ModArg,

        /// <summary>\fcolorbox{边框色}{背景色}{内容} -> \color{背景色}内容</summary>
        ColorizeSecond,

        /// <summary>\definecolor{name}{...}{...}：记录颜色名</summary>
        DefineColor,

        /// <summary>直接丢弃（含其参数）</summary>
        Drop,

        /// <summary>只删除命令名本身，保留后续定界符字符（如 \big( -> (）</summary>
        RemoveNameOnly,

        /// <summary>\ce{H2O} -> \text{H2O}</summary>
        Chemical
    }

    private readonly record struct Mapping(Rule Rule, string Text = "", int ArgIndex = 0);

    /// <summary>简单命令替换表（命令名 -> 替换文本）</summary>
    private static readonly Dictionary<string, Mapping> Rules = new(StringComparer.Ordinal)
    {
        // --- 分式 / 组合 ---
        ["dfrac"] = new(Rule.Replace, @"\frac"),
        ["tfrac"] = new(Rule.Replace, @"\frac"),
        ["cfrac"] = new(Rule.Replace, @"\frac"),
        ["dbinom"] = new(Rule.Replace, @"\binom"),
        ["tbinom"] = new(Rule.Replace, @"\binom"),
        ["genfrac"] = new(Rule.GenFrac),

        // --- 字体 ---
        ["mathscr"] = new(Rule.Replace, @"\mathcal"),
        ["boldsymbol"] = new(Rule.Replace, @"\mathbf"),
        ["Bbb"] = new(Rule.Replace, @"\mathbb"),
        ["mathds"] = new(Rule.Replace, @"\mathbb"),
        ["textbf"] = new(Rule.WrapFirst, @"\mathbf"),
        ["textit"] = new(Rule.WrapFirst, @"\mathit"),
        ["texttt"] = new(Rule.WrapFirst, @"\mathtt"),
        ["textrm"] = new(Rule.TextWrap),
        ["textnormal"] = new(Rule.TextWrap),
        ["textsl"] = new(Rule.TextWrap),
        ["textsc"] = new(Rule.TextWrap),
        ["emph"] = new(Rule.TextWrap),
        ["mbox"] = new(Rule.TextWrap),

        // --- 定界符 / 竖线 ---
        ["lvert"] = new(Rule.Replace, @"\vert"),
        ["rvert"] = new(Rule.Replace, @"\vert"),
        ["lVert"] = new(Rule.Replace, @"\Vert"),
        ["rVert"] = new(Rule.Replace, @"\Vert"),
        ["lmoustache"] = new(Rule.Drop),
        ["rmoustache"] = new(Rule.Drop),
        ["big"] = new(Rule.RemoveNameOnly),
        ["Big"] = new(Rule.RemoveNameOnly),
        ["bigg"] = new(Rule.RemoveNameOnly),
        ["Bigg"] = new(Rule.RemoveNameOnly),
        ["bigl"] = new(Rule.RemoveNameOnly),
        ["Bigl"] = new(Rule.RemoveNameOnly),
        ["biggl"] = new(Rule.RemoveNameOnly),
        ["Biggl"] = new(Rule.RemoveNameOnly),
        ["bigr"] = new(Rule.RemoveNameOnly),
        ["Bigr"] = new(Rule.RemoveNameOnly),
        ["biggr"] = new(Rule.RemoveNameOnly),
        ["Biggr"] = new(Rule.RemoveNameOnly),

        // --- 点号 / 引号 ---
        ["dotsc"] = new(Rule.Replace, @"\cdots"),
        ["dotsi"] = new(Rule.Replace, @"\ldots"),
        ["dotso"] = new(Rule.Replace, @"\ldots"),
        ["mathellipsis"] = new(Rule.Replace, @"\ldots"),
        ["prime"] = new(Rule.Replace, "'"),
        ["yen"] = new(Rule.Replace, ""),
        ["blackstar"] = new(Rule.Replace, @"\star"),
        ["eqsim"] = new(Rule.Replace, @"\simeq"),
        ["semicolon"] = new(Rule.Replace, ";"),
        ["Finv"] = new(Rule.Replace, @"\mathbb{F}"),
        ["Game"] = new(Rule.Replace, @"\mathbb{G}"),
        ["backepsilon"] = new(Rule.Replace, @"\epsilon"),
        ["impliedby"] = new(Rule.Replace, @"\Leftarrow"),
        ["mathring"] = new(Rule.KeepContent),
        ["eqqcolon"] = new(Rule.Replace, ":="),
        ["coloneqq"] = new(Rule.Replace, ":="),
        ["coloneq"] = new(Rule.Replace, "="),
        ["Doteq"] = new(Rule.Replace, @"\doteq"),
        ["digamma"] = new(Rule.Replace, @"\phi"),
        ["circledS"] = new(Rule.Replace, @"\text{S}"),
        ["cupdot"] = new(Rule.Replace, @"\cup"),
        ["idotsint"] = new(Rule.Replace, @"\int"),

        // --- 关系符 ---
        ["bmod"] = new(Rule.Replace, @"\mathrm{mod}"),
        ["mod"] = new(Rule.Replace, @"\mathrm{mod}"),
        ["pmod"] = new(Rule.ModArg),

        // --- 框 / 取消线 / 装饰 ---
        ["boxed"] = new(Rule.KeepContent),
        ["fbox"] = new(Rule.KeepContent),
        ["cancel"] = new(Rule.KeepContent),
        ["bcancel"] = new(Rule.KeepContent),
        ["xcancel"] = new(Rule.KeepContent),
        ["overbrace"] = new(Rule.ContentSup),
        ["underbracket"] = new(Rule.ContentSub),
        ["overgroup"] = new(Rule.KeepContent),
        ["undergroup"] = new(Rule.KeepContent),
        ["brace"] = new(Rule.KeepContent),
        ["brack"] = new(Rule.KeepContent),
        ["overset"] = new(Rule.SecondArgSup),
        ["underset"] = new(Rule.SecondArgSub),
        ["stackrel"] = new(Rule.SecondArgSup),
        ["substack"] = new(Rule.KeepContent),

        // --- 带标签的箭头 ---
        ["xrightarrow"] = new(Rule.ArrowLabel, @"\rightarrow"),
        ["xleftarrow"] = new(Rule.ArrowLabel, @"\leftarrow"),
        ["xleftrightarrow"] = new(Rule.ArrowLabel, @"\leftrightarrow"),
        ["xRightarrow"] = new(Rule.ArrowLabel, @"\Rightarrow"),
        ["xLeftarrow"] = new(Rule.ArrowLabel, @"\Leftarrow"),
        ["xLeftrightarrow"] = new(Rule.ArrowLabel, @"\Leftrightarrow"),
        ["xrightleftharpoons"] = new(Rule.Replace, @"\rightleftharpoons"),
        ["xhookleftarrow"] = new(Rule.Replace, @"\hookleftarrow"),
        ["xhookrightarrow"] = new(Rule.Replace, @"\hookrightarrow"),
        ["overrightarrow"] = new(Rule.Replace, @"\overline"),
        ["overleftarrow"] = new(Rule.Replace, @"\overline"),
        ["overleftrightarrow"] = new(Rule.Replace, @"\overline"),

        // --- 间距 / 占位 / 尺寸 ---
        ["hspace"] = new(Rule.Replace, @"\quad"),
        ["hfill"] = new(Rule.Replace, @"\quad"),
        ["phantom"] = new(Rule.KeepContent),
        ["vphantom"] = new(Rule.KeepContent),
        ["hphantom"] = new(Rule.KeepContent),
        ["mathstrut"] = new(Rule.Drop),
        ["smash"] = new(Rule.KeepContent),
        ["raisebox"] = new(Rule.KeepSecondArgOnly),
        ["llap"] = new(Rule.KeepContent),
        ["rlap"] = new(Rule.KeepContent),
        ["vcenter"] = new(Rule.KeepContent),

        // --- 颜色 ---
        ["textcolor"] = new(Rule.Colorize),
        ["fcolorbox"] = new(Rule.ColorizeSecond),
        ["definecolor"] = new(Rule.DefineColor),

        // --- 文本 / 链接 / 图形 ---
        ["url"] = new(Rule.TextWrap),
        ["href"] = new(Rule.KeepSecondArg),
        ["includegraphics"] = new(Rule.Drop),
        ["LaTeX"] = new(Rule.Replace, @"\text{LaTeX}"),
        ["KaTeX"] = new(Rule.Replace, @"\text{KaTeX}"),
        ["ce"] = new(Rule.Chemical),
        ["mathchoice"] = new(Rule.FirstArg),
        ["rule"] = new(Rule.Drop),
        ["char"] = new(Rule.Drop),
        ["ensuremath"] = new(Rule.KeepContent),

        // --- 宏定义（未启用宏展开时丢弃）---
        ["newcommand"] = new(Rule.Drop),
        ["renewcommand"] = new(Rule.Drop),
        ["providecommand"] = new(Rule.Drop),
        ["gdef"] = new(Rule.Drop),
        ["def"] = new(Rule.Drop),
        ["let"] = new(Rule.Drop)
    };

    /// <summary>已由 <see cref="LaTeXMacroExpander" /> 定义的命令名，改写阶段直接放行</summary>
    private static readonly HashSet<string> MacroDefinitionCommands = new(StringComparer.Ordinal)
    {
        "newcommand", "renewcommand", "providecommand", "gdef", "def", "let"
    };

    /// <summary>\operatorname* 之类带星号的后缀命令</summary>
    private static readonly Dictionary<string, string> StarredCommands = new(StringComparer.Ordinal)
    {
        ["operatorname"] = @"\operatorname"
    };

    /// <summary>执行一轮命令改写</summary>
    internal static string Map(string input, ISet<string>? definedColors = null)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var sb = new StringBuilder(input.Length + 64);
        var i = 0;

        while (i < input.Length)
        {
            if (input[i] != '\\' || i + 1 >= input.Length || !char.IsLetter(input[i + 1]))
            {
                sb.Append(input[i]);
                i++;
                continue;
            }

            var nameStart = i + 1;
            var j = nameStart;
            while (j < input.Length && char.IsLetter(input[j]))
            {
                j++;
            }

            var name = input.Substring(nameStart, j - nameStart);
            var hasStar = j < input.Length && input[j] == '*';
            var afterName = hasStar ? j + 1 : j;

            // \operatorname* → \operatorname
            if (hasStar && StarredCommands.TryGetValue(name, out var starredReplacement))
            {
                sb.Append(starredReplacement);
                i = afterName;
                continue;
            }

            // \not= → \neq；\notX → 丢弃 \not
            if (name == "not")
            {
                var k = j;
                while (k < input.Length && char.IsWhiteSpace(input[k]))
                {
                    k++;
                }

                if (k < input.Length && input[k] == '=')
                {
                    sb.Append(@"\neq");
                    i = k + 1;
                }
                else
                {
                    i = j;
                }

                continue;
            }

            // \verb|...| / \verb+...+：非花括号定界
            if (name == "verb")
            {
                var k = j;
                if (k < input.Length && !char.IsLetter(input[k]))
                {
                    var delim = input[k];
                    var end = input.IndexOf(delim, k + 1);
                    if (end > 0)
                    {
                        sb.Append(@"\text{").Append(input, k + 1, end - k - 1).Append('}');
                        i = end + 1;
                        continue;
                    }
                }
            }

            // \color{自定义色}：自定义颜色必须先用 \definecolor 定义，而 CSharpMath
            // 不支持 \definecolor，故降级为黑色，避免整条公式失败
            if (name == "color" && definedColors is { Count: > 0 })
            {
                var colorArgs = ParseArguments(input, afterName);
                if (colorArgs.Groups.Count > 0 && definedColors.Contains(colorArgs.Groups[0]))
                {
                    sb.Append(@"\color{black}");
                    i = colorArgs.Next;
                    continue;
                }
            }

            if (!Rules.TryGetValue(name, out var rule))
            {
                sb.Append(input, i, afterName - i);
                i = afterName;
                continue;
            }

            var args = ParseArguments(input, afterName);
            sb.Append(Apply(rule, name, args, definedColors));

            // Replace / RemoveNameOnly 只改写命令名本身，其后参数原样保留
            var consumesArguments = rule.Rule is not (Rule.Replace or Rule.RemoveNameOnly);
            i = consumesArguments ? args.Next : afterName;
        }

        return sb.ToString();
    }

    /// <summary>删除白名单之外的命令（宽容模式），保留其参数内容</summary>
    internal static string DropUnknown(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var sb = new StringBuilder(input.Length + 32);
        var i = 0;

        while (i < input.Length)
        {
            if (input[i] != '\\' || i + 1 >= input.Length || !char.IsLetter(input[i + 1]))
            {
                sb.Append(input[i]);
                i++;
                continue;
            }

            var nameStart = i + 1;
            var j = nameStart;
            while (j < input.Length && char.IsLetter(input[j]))
            {
                j++;
            }

            var name = input.Substring(nameStart, j - nameStart);

            // \begin{env} / \end{env}：环境名交由环境改写阶段处理
            if (name is "begin" or "end")
            {
                sb.Append(input, i, j - i);
                i = j;
                continue;
            }

            if (LaTeXSupportedCommands.Contains(name) || Rules.ContainsKey(name) ||
                MacroDefinitionCommands.Contains(name))
            {
                sb.Append(input, i, j - i);
                i = j;
                continue;
            }

            // 未知命令：删除命令名，若后面紧跟 { } 则保留内容
            var after = j;
            var args = ParseArguments(input, after);
            if (args.Groups.Count > 0)
            {
                sb.Append(args.Groups[0]);
                after = args.Next;
            }

            i = after;
        }

        return sb.ToString();
    }

    private readonly record struct ParsedArgs(List<string> Groups, string? Optional, int Next);

    private static ParsedArgs ParseArguments(string input, int start)
    {
        var groups = new List<string>(2);
        string? optional = null;
        var i = start;

        // 跳过命令名与参数之间的空白
        while (i < input.Length && char.IsWhiteSpace(input[i]))
        {
            i++;
        }

        if (i < input.Length && input[i] == '[')
        {
            var end = FindClosing(input, i, '[', ']');
            if (end > 0)
            {
                optional = input.Substring(i + 1, end - i - 1);
                i = end + 1;
            }
        }

        while (i < input.Length && input[i] == '{')
        {
            var end = FindClosing(input, i, '{', '}');
            if (end < 0)
            {
                break;
            }

            groups.Add(input.Substring(i + 1, end - i - 1));
            i = end + 1;
        }

        return new ParsedArgs(groups, optional, i);
    }

    /// <summary>查找配对的括号（支持嵌套）</summary>
    private static int FindClosing(string s, int open, char openChar, char closeChar)
    {
        var depth = 0;
        for (var i = open; i < s.Length; i++)
        {
            if (s[i] == openChar)
            {
                depth++;
            }
            else if (s[i] == closeChar)
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private static string Apply(Mapping rule, string name, ParsedArgs args, ISet<string>? definedColors)
    {
        switch (rule.Rule)
        {
            case Rule.Replace:
                return rule.Text;

            case Rule.KeepContent:
                return args.Groups.Count > 0 ? args.Groups[0] : string.Empty;

            case Rule.KeepSecondArg:
                return args.Groups.Count > 1 ? args.Groups[1] : string.Empty;

            case Rule.KeepSecondArgOnly:
                return args.Groups.Count > 1 ? args.Groups[1] : string.Empty;

            case Rule.WrapFirst:
                return args.Groups.Count > 0 ? rule.Text + "{" + args.Groups[0] + "}" : string.Empty;

            case Rule.TextWrap:
                return args.Groups.Count > 0 ? @"\text{" + args.Groups[0] + "}" : string.Empty;

            case Rule.SecondArgSup:
                return args.Groups.Count > 1
                    ? args.Groups[1] + "^{" + args.Groups[0] + "}"
                    : args.Groups.Count > 0 ? args.Groups[0] : string.Empty;

            case Rule.SecondArgSub:
                return args.Groups.Count > 1
                    ? args.Groups[1] + "_{" + args.Groups[0] + "}"
                    : args.Groups.Count > 0 ? args.Groups[0] : string.Empty;

            case Rule.ContentSup:
            {
                if (args.Groups.Count == 0)
                {
                    return string.Empty;
                }

                // \overbrace{a}^{n}：第二个参数组可能是上标，需转成 ^{...}
                var sup = args.Groups.Count > 1 ? args.Groups[1] : string.Empty;
                return sup.Length == 0 ? args.Groups[0] : args.Groups[0] + "^{" + sup + "}";
            }

            case Rule.ContentSub:
            {
                if (args.Groups.Count == 0)
                {
                    return string.Empty;
                }

                var sub = args.Groups.Count > 1 ? args.Groups[1] : string.Empty;
                return sub.Length == 0 ? args.Groups[0] : args.Groups[0] + "_{" + sub + "}";
            }

            case Rule.ArrowLabel:
            {
                if (args.Groups.Count == 0)
                {
                    return rule.Text;
                }

                return rule.Text + "^{" + args.Groups[0] + "}";
            }

            case Rule.GenFrac:
            {
                if (args.Groups.Count < 2)
                {
                    return string.Empty;
                }

                var num = args.Groups[^2];
                var den = args.Groups[^1];
                return @"\frac{" + num + "}{" + den + "}";
            }

            case Rule.FirstArg:
                return args.Groups.Count > 0 ? args.Groups[0] : string.Empty;

            case Rule.Colorize:
            {
                if (args.Groups.Count < 2)
                {
                    return string.Empty;
                }

                var color = args.Groups[0];
                var body = args.Groups[1];
                if (definedColors != null && definedColors.Contains(color))
                {
                    definedColors.Remove(color);
                }

                return @"\color{" + color + "}" + body;
            }

            case Rule.ModArg:
            {
                if (args.Groups.Count == 0)
                {
                    return string.Empty;
                }

                return @"(\mathrm{mod}\ " + args.Groups[0] + ")";
            }

            case Rule.ColorizeSecond:
            {
                if (args.Groups.Count < 3)
                {
                    return args.Groups.Count > 0 ? args.Groups[^1] : string.Empty;
                }

                return @"\color{" + args.Groups[1] + "}" + args.Groups[2];
            }

            case Rule.DefineColor:
            {
                if (args.Groups.Count > 0 && definedColors != null)
                {
                    definedColors.Add(args.Groups[0]);
                }

                return string.Empty;
            }

            case Rule.Drop:
                return string.Empty;

            case Rule.RemoveNameOnly:
                return string.Empty;

            case Rule.Chemical:
            {
                if (args.Groups.Count == 0)
                {
                    return string.Empty;
                }

                // mhchem 简写：去掉子/上标标记后按文本显示
                var body = args.Groups[0].Replace("_", string.Empty).Replace("^", string.Empty);
                return @"\text{" + body + "}";
            }

            default:
                return string.Empty;
        }
    }

}
