using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;
using TextMateSharp.Grammars;
using TextMateSharp.Registry;
using TextMateSharp.Themes;
using TmFontStyle = TextMateSharp.Themes.FontStyle;
using WpfFontStyle = System.Windows.FontStyle;
using WpfFontWeight = System.Windows.FontWeight;
using MarkdownRenderX.Wpf.Controls.MarkdownRender;

namespace MarkdownRenderX.Wpf.CodeRender;

/// <summary>
///     基于 AvalonEdit + TextMate 的代码块渲染器。
///     <list type="bullet">
///         <item>使用 <see cref="TextEditor" /> 渲染，具备滚动与文本选择能力；“复制”仍由外部按钮完成，行为不变。</item>
///         <item>语法高亮交由 TextMateSharp 内置语法处理，覆盖 TypeScript、Rust、C/C++、Java、Go、Python、JSONC、YAML、Dockerfile、PowerShell、Groovy 等数十种语言。</item>
///         <item>语言解析顺序：语言 ID → 别名归一化（如 <c>ts</c> / <c>rs</c> / <c>c++</c>）→ 文件扩展名；无法识别时退化为纯文本着色，不会抛异常。</item>
///         <item><see cref="RegistryOptions" /> 按主题缓存（其内部缓存已编译的 grammar），避免每个代码块都重新编译语法。</item>
///     </list>
/// </summary>
public static class CodeRender
{
    #region 静态资源

    /// <summary>
    ///     主题 → RegistryOptions 缓存。RegistryOptions 内部会缓存已编译的 grammar，
    ///     因此按主题复用可避免每个代码块都触发一次 grammar 编译（首次编译约 10~40ms）。
    /// </summary>
    private static readonly Dictionary<ThemeName, RegistryOptions> RegistryCache = new();

    /// <summary>主题 → Registry 缓存（含已加载的 grammar 与解析后的 Theme）。</summary>
    private static readonly Dictionary<ThemeName, Registry> RegistryMap = new();

    /// <summary>主题 → 解析后的 TextMate 主题（颜色表）。</summary>
    private static readonly Dictionary<ThemeName, Theme> ThemeCache = new();

    /// <summary>主题 → 已加载 grammar 缓存（scopeName → IGrammar）。</summary>
    private static readonly Dictionary<ThemeName, Dictionary<string, IGrammar>> GrammarCache = new();

    /// <summary>代码块字体（缓存解析结果，避免每个代码块都查一次资源）。</summary>
    private static FontFamily? s_codeFontFamily;

    /// <summary>
    ///     Markdown 语言标识 → TextMate 语言 ID 的别名表。
    ///     TextMateSharp 只认语言 ID 或扩展名，像 <c>ts</c> / <c>rs</c> / <c>py</c> / <c>c++</c> 这类需要先归一化。
    /// </summary>
    private static readonly Dictionary<string, string> LanguageAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        // 前端 / 脚本
        { "ts", "typescript" },
        { "typescript", "typescript" },
        { "tsx", "typescriptreact" },
        { "js", "javascript" },
        { "mjs", "javascript" },
        { "cjs", "javascript" },
        { "node", "javascript" },
        { "jsx", "javascriptreact" },
        { "htm", "html" },
        { "xhtml", "html" },
        { "vue", "html" },
        { "svelte", "html" },
        { "astro", "html" },
        { "css3", "css" },
        { "sass", "scss" },
        { "hbs", "handlebars" },

        // 系统级语言
        { "rs", "rust" },
        { "py", "python" },
        { "python3", "python" },
        { "cs", "csharp" },
        { "c#", "csharp" },
        { "golang", "go" },
        { "kt", "kotlin" },
        { "kts", "kotlin" },
        { "h", "cpp" },
        { "hpp", "cpp" },
        { "cc", "cpp" },
        { "cxx", "cpp" },
        { "c++", "cpp" },
        { "cu", "cuda-cpp" },
        { "cuda", "cuda-cpp" },
        { "objc", "objective-c" },
        { "objcpp", "objective-cpp" },
        { "mm", "objective-cpp" },
        { "vbnet", "vb" },
        { "fs", "fsharp" },
        { "as", "x86asm" },
        { "nasm", "x86asm" },

        // 配置 / 数据
        { "json5", "json" },
        { "jsonl", "json" },
        { "yml", "yaml" },
        { "toml", "ini" },
        { "conf", "ini" },
        { "cfg", "ini" },
        { "env", "ini" },
        { "docker", "dockerfile" },
        { "containerfile", "dockerfile" },
        { "md", "markdown" },
        { "mkd", "markdown" },
        { "xaml", "xml" },
        { "axaml", "xml" },
        { "svg", "xml" },
        { "cshtml", "razor" },

        // Shell / 终端
        { "sh", "shellscript" },
        { "bash", "shellscript" },
        { "zsh", "shellscript" },
        { "shell", "shellscript" },
        { "console", "shellscript" },
        { "cmd", "bat" },
        { "batch", "bat" },
        { "ps1", "powershell" },
        { "pwsh", "powershell" },
        { "ps", "powershell" },

        // 构建 / 其他
        { "make", "makefile" },
        { "cmake", "makefile" },
        { "cmakelists", "makefile" },
        { "gradle", "groovy" },
        { "rb", "ruby" },
        { "jl", "julia" },
        { "clj", "clojure" },
        { "cljs", "clojure" },
        { "pl", "perl" },
        { "patch", "diff" },
        { "tex", "latex" },
        { "styl", "css" },
        { "glsl", "hlsl" },
        { "vert", "hlsl" },
        { "frag", "hlsl" },
        { "shader", "shaderlab" },
        { "typ", "typst" },

        // 纯文本类：TextMate 里 text.log 是最接近“无高亮”的 grammar
        { "txt", "log" },
        { "text", "log" },
        { "plain", "log" },
        { "plaintext", "log" },
        { "output", "log" },
        { "terminal", "shellscript" }
    };

    /// <summary>
    ///     语言 ID → 扩展名：当语言 ID 与别名都解析不到 scope 时，用扩展名再兜底一次。
    /// </summary>
    private static readonly Dictionary<string, string> LanguageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        { "typescript", ".ts" },
        { "typescriptreact", ".tsx" },
        { "javascript", ".js" },
        { "javascriptreact", ".jsx" },
        { "rust", ".rs" },
        { "python", ".py" },
        { "csharp", ".cs" },
        { "go", ".go" },
        { "kotlin", ".kt" },
        { "swift", ".swift" },
        { "dart", ".dart" },
        { "ruby", ".rb" },
        { "php", ".php" },
        { "java", ".java" },
        { "groovy", ".groovy" },
        { "lua", ".lua" },
        { "json", ".json" },
        { "jsonc", ".jsonc" },
        { "yaml", ".yaml" },
        { "ini", ".ini" },
        { "toml", ".toml" },
        { "xml", ".xml" },
        { "html", ".html" },
        { "css", ".css" },
        { "scss", ".scss" },
        { "less", ".less" },
        { "markdown", ".md" },
        { "dockerfile", ".dockerfile" },
        { "makefile", ".mk" },
        { "shellscript", ".sh" },
        { "powershell", ".ps1" },
        { "bat", ".bat" },
        { "sql", ".sql" },
        { "diff", ".diff" },
        { "log", ".log" },
        { "latex", ".tex" },
        { "c", ".c" },
        { "cpp", ".cpp" },
        { "cuda-cpp", ".cu" },
        { "hlsl", ".hlsl" },
        { "shaderlab", ".shader" },
        { "objective-c", ".m" },
        { "objective-cpp", ".mm" },
        { "fsharp", ".fs" },
        { "vb", ".vb" },
        { "perl", ".pl" },
        { "clojure", ".clj" },
        { "julia", ".jl" },
        { "r", ".r" },
        { "pascal", ".pas" },
        { "typst", ".typ" },
        { "razor", ".razor" },
        { "x86asm", ".asm" },
        { "ignore", ".gitignore" },
        { "properties", ".properties" },
        { "asciidoc", ".adoc" },
        { "coffeescript", ".coffee" },
        { "handlebars", ".hbs" }
    };

    /// <summary>无法识别语言时使用的退避 grammar（text.log 等价于无高亮，且必然存在）。</summary>
    private const string FallbackScopeName = "text.log";

    #endregion

    #region 语言解析

    /// <summary>
    ///     把 Markdown 里写的语言标识归一化成 TextMate 可用的 scope 名。
    /// </summary>
    /// <param name="language">代码块标注，如 <c>ts</c>、<c>rust</c>、<c>c++</c>、<c>jsonc</c>，也兼容 <c>```csharp title=demo</c> 这类带附加信息的写法。</param>
    /// <param name="options">当前主题对应的 <see cref="RegistryOptions" />。</param>
    /// <returns>可用的 scope 名；无法识别时返回 <see langword="null" />。</returns>
    public static string? ResolveScopeName(string? language, RegistryOptions options)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return null;
        }

        // Markdown 中常见写法："```csharp title=foo"、"{.ts}"、"ts,typescript"，只取第一个有效 token
        var token = language
            .Split([' ', '\t', '\r', '\n', ',', ';', '{', '}', '(', ')', '[', ']'], StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault();

        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        token = token.TrimStart('.').Trim();

        // 1) 直接作为 TextMate 语言 ID
        var scope = options.GetScopeByLanguageId(token);
        if (!string.IsNullOrEmpty(scope))
        {
            return scope;
        }

        // 2) 别名归一化为标准语言 ID
        var languageId = token;
        if (LanguageAliases.TryGetValue(token, out var mapped))
        {
            languageId = mapped;
            scope = options.GetScopeByLanguageId(languageId);
            if (!string.IsNullOrEmpty(scope))
            {
                return scope;
            }
        }

        // 3) 当作文件扩展名
        scope = options.GetScopeByExtension("." + token);
        if (!string.IsNullOrEmpty(scope))
        {
            return scope;
        }

        // 4) 别名对应语言 ID 的扩展名
        if (LanguageExtensions.TryGetValue(languageId, out var extension))
        {
            scope = options.GetScopeByExtension(extension);
            if (!string.IsNullOrEmpty(scope))
            {
                return scope;
            }
        }

        return null;
    }

    #endregion

    #region 渲染

    /// <summary>
    ///     渲染代码块。
    /// </summary>
    /// <param name="code">代码内容。</param>
    /// <param name="language">代码块语言标识，可为空或无法识别（此时退化为纯文本）。</param>
    /// <param name="themeName">TextMate 主题（浅色用 <see cref="ThemeName.LightPlus" />，深色用 <see cref="ThemeName.DarkPlus" />）。</param>
    /// <returns>只读的 <see cref="TextEditor" /> 控件。</returns>
    public static Control Render(string? code, string? language, ThemeName themeName)
    {
        var options = GetOrCreateRegistryOptions(themeName);

        var editor = new TextEditor
        {
            Text = code ?? string.Empty,
            IsReadOnly = true,
            ShowLineNumbers = false,
            WordWrap = false, // 代码保持原样不折行，超出宽度时水平滚动
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = GetCodeFontFamily(),
            FontSize = 13,
            Padding = new Thickness(6, 4, 6, 4),
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent
        };

        // 只读展示：隐藏输入光标
        editor.TextArea.Caret.CaretBrush = Brushes.Transparent;

        // 关闭编辑器特有的交互与装饰，让输出更像静态代码块
        editor.Options.EnableHyperlinks = false;
        editor.Options.EnableEmailHyperlinks = false;
        editor.Options.EnableTextDragDrop = false;
        editor.Options.EnableVirtualSpace = false;
        editor.Options.AllowScrollBelowDocument = false;
        editor.Options.HighlightCurrentLine = false;

        // 语法着色器（TextMateSharp 驱动）
        var colorizer = new TextMateColorizer(themeName, options, language);
        editor.TextArea.TextView.LineTransformers.Add(colorizer);

        // 只读文本：去掉聚焦时的选区以外的交互干扰
        editor.TextArea.SelectionBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#405A7DFF"));
        editor.TextArea.SelectionForeground = null;
        editor.TextArea.SelectionBorder = new Pen(Brushes.Transparent, 1);

        return editor;
    }

    private static FontFamily GetCodeFontFamily()
    {
        if (s_codeFontFamily != null)
        {
            return s_codeFontFamily;
        }

        // 优先复用宿主应用提供的等宽字体资源，取不到时回退到通用等宽字体串
        if (Application.Current is { } app && app.TryFindResource("Jbm") is FontFamily fontFamily)
        {
            return s_codeFontFamily = fontFamily;
        }

        return s_codeFontFamily = new FontFamily("Consolas, Cascadia Mono, JetBrains Mono, Menlo, DejaVu Sans Mono, monospace");
    }

    #endregion

    #region Registry / 主题缓存

    private static RegistryOptions GetOrCreateRegistryOptions(ThemeName themeName)
    {
        lock (RegistryCache)
        {
            if (!RegistryCache.TryGetValue(themeName, out var options))
            {
                options = new RegistryOptions(themeName);
                RegistryCache[themeName] = options;
            }

            return options;
        }
    }

    internal static Theme GetTheme(ThemeName themeName)
    {
        lock (ThemeCache)
        {
            if (ThemeCache.TryGetValue(themeName, out var theme))
            {
                return theme;
            }

            var options = GetOrCreateRegistryOptions(themeName);
            var raw = options.GetDefaultTheme();
            var created = Theme.CreateFromRawTheme(raw, options);
            ThemeCache[themeName] = created;
            return created;
        }
    }

    private static Registry GetRegistry(ThemeName themeName)
    {
        lock (RegistryMap)
        {
            if (RegistryMap.TryGetValue(themeName, out var registry))
            {
                return registry;
            }

            var options = GetOrCreateRegistryOptions(themeName);
            var created = new Registry(options);
            RegistryMap[themeName] = created;
            return created;
        }
    }

    internal static IGrammar? GetGrammar(ThemeName themeName, string scopeName)
    {
        lock (GrammarCache)
        {
            if (!GrammarCache.TryGetValue(themeName, out var map))
            {
                map = new Dictionary<string, IGrammar>(StringComparer.OrdinalIgnoreCase);
                GrammarCache[themeName] = map;
            }

            if (map.TryGetValue(scopeName, out var grammar))
            {
                return grammar;
            }

            try
            {
                var registry = GetRegistry(themeName);
                grammar = registry.LoadGrammar(scopeName);
                if (grammar != null)
                {
                    map[scopeName] = grammar;
                }

                return grammar;
            }
            catch
            {
                return null;
            }
        }
    }

    #endregion
}

/// <summary>
///     基于 TextMateSharp 的语法着色器：把 TextMate 的分词结果映射到 AvalonEdit 的 VisualLine 上。
///     <para>
///         每一行的着色按 TextMate 状态栈逐行推进；由于渲染的是只读文本，
///         文档不变的期间直接复用已算好的结果，避免重复分词。
///     </para>
/// </summary>
internal sealed class TextMateColorizer : DocumentColorizingTransformer
{
    private readonly ThemeName _themeName;
    private readonly RegistryOptions _options;
    private readonly string? _language;
    private readonly Theme _theme;

    private readonly Dictionary<int, List<ColorizerToken>> _lineCache = new();
    private IGrammar? _grammar;
    private bool _grammarResolved;

    public TextMateColorizer(ThemeName themeName, RegistryOptions options, string? language)
    {
        _themeName = themeName;
        _options = options;
        _language = language;
        _theme = CodeRender.GetTheme(themeName);
    }

    protected override void ColorizeLine(DocumentLine line)
    {
        var grammar = ResolveGrammar();
        if (grammar == null)
        {
            return;
        }

        if (!_lineCache.TryGetValue(line.LineNumber, out var tokens))
        {
            tokens = Tokenize(grammar, line);
            _lineCache[line.LineNumber] = tokens;
        }

        var lineStart = line.Offset;
        foreach (var token in tokens)
        {
            var start = lineStart + token.Start;
            var end = lineStart + token.End;
            if (end <= start)
            {
                continue;
            }

            var color = token.Color;
            var fontWeight = token.Bold ? FontWeights.Bold : (WpfFontWeight?)null;
            var fontStyle = token.Italic ? FontStyles.Italic : (WpfFontStyle?)null;

            ChangeLinePart(start, end, element =>
            {
                if (color != null)
                {
                    element.TextRunProperties.SetForegroundBrush(color);
                }

                if (fontWeight != null || fontStyle != null)
                {
                    var tf = element.TextRunProperties.Typeface;
                    element.TextRunProperties.SetTypeface(new Typeface(
                        tf.FontFamily,
                        fontStyle ?? tf.Style,
                        fontWeight ?? tf.Weight,
                        tf.Stretch));
                }
            });
        }
    }

    private IGrammar? ResolveGrammar()
    {
        if (_grammarResolved)
        {
            return _grammar;
        }

        _grammarResolved = true;
        var scope = CodeRender.ResolveScopeName(_language, _options);
        _grammar = CodeRender.GetGrammar(_themeName, string.IsNullOrEmpty(scope) ? "text.log" : scope);
        return _grammar;
    }

    private List<ColorizerToken> Tokenize(IGrammar grammar, DocumentLine line)
    {
        var result = new List<ColorizerToken>();
        var lineNumber = line.LineNumber;

        // 取这一行的原始文本（不含换行符）
        var text = CurrentContext.Document.GetText(line.Offset, line.Length);

        // 需要从文档首行开始累积状态栈；缓存上一行的结束栈，避免每次从头重算。
        IStateStack? state = null;
        if (lineNumber > 1 && _stateStacks.TryGetValue(lineNumber - 1, out var previous))
        {
            state = previous;
        }
        else if (lineNumber > 1)
        {
            // 缓存丢失（例如首次进入某行）：从第一行开始推进
            state = RebuildStateUpTo(grammar, lineNumber - 1);
        }

        ITokenizeLineResult tokenized;
        try
        {
            tokenized = state == null
                ? grammar.TokenizeLine(new LineText(text))
                : grammar.TokenizeLine(new LineText(text), state, TimeSpan.FromSeconds(1));
        }
        catch
        {
            return result;
        }

        _stateStacks[lineNumber] = tokenized.RuleStack;

        foreach (var token in tokenized.Tokens)
        {
            var start = token.StartIndex;
            var end = Math.Min(token.EndIndex, line.Length);
            if (end <= start)
            {
                continue;
            }

            var style = ResolveStyle(token.Scopes);
            result.Add(new ColorizerToken(start, end, style.Color, style.Bold, style.Italic));
        }

        return result;
    }

    private readonly Dictionary<int, IStateStack> _stateStacks = new();

    private IStateStack? RebuildStateUpTo(IGrammar grammar, int targetLine)
    {
        IStateStack? state = null;
        for (var i = 1; i <= targetLine; i++)
        {
            var line = CurrentContext.Document.GetLineByNumber(i);
            var text = CurrentContext.Document.GetText(line.Offset, line.Length);
            try
            {
                var tokenized = state == null
                    ? grammar.TokenizeLine(new LineText(text))
                    : grammar.TokenizeLine(new LineText(text), state, TimeSpan.FromSeconds(1));
                state = tokenized.RuleStack;
                _stateStacks[i] = state;
            }
            catch
            {
                return state;
            }
        }

        return state;
    }

    private (Brush? Color, bool Bold, bool Italic) ResolveStyle(IList<string> scopes)
    {
        if (scopes == null || scopes.Count == 0)
        {
            return (null, false, false);
        }

        List<ThemeTrieElementRule> rules;
        try
        {
            rules = _theme.Match(scopes);
        }
        catch
        {
            return (null, false, false);
        }

        if (rules == null || rules.Count == 0)
        {
            return (null, false, false);
        }

        Brush? brush = null;
        var bold = false;
        var italic = false;

        // Match 返回按匹配优先级排序的规则；取第一个设置了前景色的规则，
        // 字体样式则取第一个显式设置过的（未设置的是 NotSet）。
        foreach (var rule in rules)
        {
            if (brush == null && rule.foreground > 0)
            {
                var hex = _theme.GetColor(rule.foreground);
                if (!string.IsNullOrEmpty(hex))
                {
                    try
                    {
                        var c = (Color)ColorConverter.ConvertFromString(hex);
                        brush = new SolidColorBrush(c);
                        brush.Freeze();
                    }
                    catch
                    {
                        // ignore malformed color
                    }
                }
            }

            if (rule.fontStyle != TmFontStyle.NotSet && !bold && !italic)
            {
                bold = (rule.fontStyle & TmFontStyle.Bold) != 0;
                italic = (rule.fontStyle & TmFontStyle.Italic) != 0;
            }

            if (brush != null && (bold || italic || rule.fontStyle != TmFontStyle.NotSet))
            {
                break;
            }
        }

        return (brush, bold, italic);
    }

    private readonly record struct ColorizerToken(int Start, int End, Brush? Color, bool Bold, bool Italic);
}

