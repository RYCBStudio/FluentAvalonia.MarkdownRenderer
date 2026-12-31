import pathlib
import re
import xml.etree.ElementTree as ET

ROOT = pathlib.Path(__file__).resolve().parent.parent
AV = ROOT / "MarkdownRenderX.Avalonia" / "Themes"
OUT = ROOT / "MarkdownRenderX.Wpf" / "Themes"
OUT.mkdir(parents=True, exist_ok=True)

STYLE_FILES = ["Default.axaml", "OrangeHeart.axaml", "Inkiness.axaml", "ColorfulPurple.axaml", "TechnologyBlue.axaml"]

ALLOW_PROPS = {
    "BorderBrush", "BorderThickness", "Padding", "Margin", "MinWidth", "CornerRadius",
    "Background", "Foreground", "FontSize", "FontWeight", "FontStyle",
    "TextWrapping", "LineHeight", "TextAlignment", "HorizontalAlignment",
}

def norm(v: str) -> str:
    return ",".join(v.split())

def esc(v: str) -> str:
    return v.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace('"', "&quot;")

styles_out = []
skipped = []
seen = {}

for name in STYLE_FILES:
    tree = ET.parse(AV / "Styles" / name)
    root = tree.getroot()
    for style in root:
        if not style.tag.endswith("Style"):
            continue
        sel = style.attrib.get("Selector", "")
        m = re.match(r"^(SelectableTextBlock|Border|Button)\.(Md[A-Za-z0-9_]+)$", sel)
        if not m:
            skipped.append(sel or "(empty selector)")
            continue
        target, key = m.group(1), m.group(2)
        # Skip the unused Border heading styles (they collide with the SelectableTextBlock ones)
        if target == "Border" and re.match(r"^MdH[1-6n]", key):
            continue
        setters = []
        for setter in style:
            if not setter.tag.endswith("Setter"):
                continue
            prop = setter.attrib.get("Property", "")
            val = setter.attrib.get("Value", "")
            if prop not in ALLOW_PROPS:
                skipped.append(f"{sel} {prop}")
                continue
            if prop in ("Margin", "Padding", "BorderThickness", "CornerRadius"):
                val = norm(val)
            setters.append(f'        <Setter Property="{prop}" Value="{esc(val)}" />')

        if key in seen:
            idx = seen[key]
            styles_out[idx] = (styles_out[idx][0], styles_out[idx][1] + setters)
            continue

        seen[key] = len(styles_out)
        styles_out.append((f'<Style x:Key="{esc(key)}" TargetType="{{x:Type {'ctl:SelectableTextBlock' if target == 'SelectableTextBlock' else target}}}">', setters))

blocks = []
for header, setters in styles_out:
    if setters:
        blocks.append(header + "\n" + "\n".join(setters) + "\n    </Style>")
    else:
        blocks.append(header[:-1] + " />")

styles_xaml = '''<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:md="clr-namespace:MarkdownRenderX.Wpf.Controls.MarkdownRender"
                    xmlns:ctl="clr-namespace:MarkdownRenderX.Wpf.Controls">

    <!--
        由 Avalonia 版 Themes/Styles/*.axaml 生成（构建期脚本生成，保持与源同步）。
        WPF 没有类选择器，这里改为「按资源键套用 Style」：键名与原类名一致
        （Default 主题无后缀，其余主题带 _OrangeHeart / _Inkiness / _ColorfulPurple / _TechnologyBlue 后缀）。
        MdAlertBox 的默认样式在 Themes/Generic.xaml（DefaultStyleKey 约定）。
    -->
    <!-- 公共样式（手工补充：对应 Avalonia 默认样式表中与选择器无关的固定类） -->
    <Style x:Key="markdown" TargetType="{x:Type ctl:SelectableTextBlock}" />
    <Style x:Key="MdLinkUnderline" TargetType="{x:Type Border}">
        <Setter Property="Background" Value="{DynamicResource MdAccentTextFillColorPrimaryBrush}" />
        <Setter Property="Height" Value="1" />
        <Setter Property="HorizontalAlignment" Value="Left" />
        <Setter Property="VerticalAlignment" Value="Bottom" />
    </Style>

''' + "\n".join("    " + b for b in blocks) + "\n</ResourceDictionary>\n"

(OUT / "Styles.xaml").write_text(styles_xaml, encoding="utf-8")
print("Styles.xaml written, keys:", len(seen))
print("skipped:", skipped[:20], "... total", len(skipped))
