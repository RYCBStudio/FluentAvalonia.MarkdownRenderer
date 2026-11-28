namespace MarkdownRenderX.Avalonia.KaTeX;

/// <summary>
///     CSharpMath 已实测支持的 LaTeX 命令白名单（341 条）。
///     <para>
///         来源：对 CSharpMath.Avalonia 1.0.0-pre.2 逐条实测（385 条命令 + 补充符号），
///         取其中无解析错误者。用于"宽容模式"判定：白名单之外的命令会被视为
///         后端不支持，改为丢弃命令名并保留参数内容，避免整条公式渲染失败。
///     </para>
/// </summary>
internal static class LaTeXSupportedCommands
{
    internal static readonly HashSet<string> All = new(StringComparer.Ordinal)
    {
        "Box", "Bumpeq", "Cap", "Cup", "Delta", "Gamma", "Im", "Lambda",
        "Leftarrow", "Leftrightarrow", "Longleftarrow", "Longleftrightarrow", "Longrightarrow", "Omega", "P", "Phi",
        "Pi", "Pr", "Psi", "Re", "Rightarrow", "S", "Sigma", "TeX",
        "Theta", "Upsilon", "Vdash", "Vert", "Xi", "acute", "aleph", "alpha",
        "angle", "approx", "approxeq", "arccos", "arcsin", "arctan", "arg", "ast",
        "atop", "backprime", "backsim", "backsimeq", "backslash", "bar", "barwedge", "because",
        "beta", "beth", "bf", "bigcap", "bigcirc", "bigcup", "bigoplus", "bigotimes",
        "bigsqcup", "bigstar", "bigtriangledown", "bigtriangleup", "biguplus", "bigvee", "bigwedge", "binom",
        "blacklozenge", "blacksquare", "blacktriangle", "blacktriangleleft", "blacktriangleright", "bm", "bot", "brace",
        "brack", "breve", "bullet", "bumpeq", "cap", "cdot", "cdotp", "cdots",
        "check", "checkmark", "chi", "choose", "circ", "circeq", "circledR", "clubsuit",
        "colon", "color", "colorbox", "complement", "cong", "coprod", "copyright", "cos",
        "cosh", "cot", "coth", "csc", "cup", "curlyvee", "curlywedge", "dagger",
        "daleth", "ddagger", "ddddot", "ddot", "ddots", "deg", "degree", "delta",
        "det", "diagdown", "diagup", "diamond", "diamondsuit", "dim", "displaystyle", "div",
        "dot", "doteq", "doteqdot", "dotplus", "dots", "dotsb", "downarrow", "ell",
        "emptyset", "epsilon", "eqcirc", "equiv", "eta", "eth", "exists", "exp",
        "flat", "forall", "frac", "gamma", "gcd", "ge", "geq", "geqq",
        "geqslant", "gets", "gimel", "gnapprox", "gneq", "gneqq", "grave", "gtreqless",
        "gtrless", "gtrsim", "hat", "hbar", "heartsuit", "hom", "hookleftarrow", "hookrightarrow",
        "iff", "imath", "implies", "in", "inf", "infty", "int", "iota",
        "it", "jmath", "kappa", "ker", "lambda", "langle", "lceil", "ldotp",
        "ldots", "le", "left", "leftarrow", "leftrightarrow", "leftrightsquigarrow", "leq", "leqq",
        "leqslant", "lesseqgtr", "lessgtr", "lesssim", "lfloor", "lgroup", "lim", "liminf",
        "limits", "limsup", "ln", "lnapprox", "lneq", "lneqq", "log", "longleftarrow",
        "longleftrightarrow", "longmapsto", "longrightarrow", "lozenge", "maltese", "mapsto", "mathbb", "mathbf",
        "mathcal", "mathfrak", "mathit", "mathrm", "mathsf", "mathtt", "max", "measuredangle",
        "mho", "mid", "min", "models", "mp", "mu", "nabla", "natural",
        "ncong", "ne", "nearrow", "neg", "neq", "nexists", "ni", "nmid",
        "nolimits", "notin", "nparallel", "nsim", "nsubseteq", "nu", "nwarrow", "odot",
        "oiiint", "oiint", "oint", "omega", "omicron", "ominus", "operatorname", "oplus",
        "oslash", "otimes", "over", "overline", "parallel", "partial", "perp", "phi",
        "pi", "pm", "pounds", "prod", "propto", "psi", "qquad", "quad",
        "rangle", "rceil", "rfloor", "rgroup", "rho", "right", "rightarrow", "rightharpoonup",
        "rightleftharpoons", "rightsquigarrow", "rm", "scriptscriptstyle", "scriptstyle", "searrow", "sec", "setminus",
        "sf", "sharp", "sigma", "simeq", "sin", "sinh", "smallsetminus", "spadesuit",
        "sphericalangle", "sqcap", "sqcup", "sqrt", "sqsubseteq", "square", "star", "subset",
        "subseteq", "subsetneq", "sum", "sup", "supset", "supseteq", "swarrow", "tan",
        "tanh", "tau", "text", "textstyle", "therefore", "theta", "tilde", "times",
        "to", "top", "triangle", "triangleleft", "triangleq", "triangleright", "tt", "twoheadrightarrow",
        "underbrace", "underline", "uparrow", "updownarrow", "uplus", "upsilon", "vDash", "varkappa",
        "varnothing", "vdots", "vec", "vee", "veebar", "vert", "wedge", "widehat",
        "widetilde", "wp", "wr", "xi", "zeta",
    };

    /// <summary>是否已实测支持</summary>
    internal static bool Contains(string command) => All.Contains(command);
}
