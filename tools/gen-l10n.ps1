# Regenerates src/l10n.cs from src/l10n.tsv.
# TSV columns: zh-CN <tab> zh-TW <tab> English <tab> Русский <tab> Français <tab> 日本語
# "{NL}" in a cell becomes a newline.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSCommandPath)
$tsv = Get-Content (Join-Path $root 'src\l10n.tsv') -Encoding UTF8
$rows = $tsv | Where-Object { $_.Trim().Length -gt 0 } | ForEach-Object { ,($_ -split "`t") }

function CQ([string]$s) {
    $x = $s.Replace('{NL}', '<<<NL>>>')
    $out = New-Object Text.StringBuilder
    foreach ($ch in $x.ToCharArray()) {
        if ($ch -eq '\') { [void]$out.Append('\\'); continue }
        if ($ch -eq '"') { [void]$out.Append('\"'); continue }
        [void]$out.Append($ch)
    }
    return '"' + $out.ToString().Replace('<<<NL>>>', '\n') + '"'
}

$sb = New-Object Text.StringBuilder
$head = @(
'using System.Collections.Generic;',
'',
'static class L',
'{',
'    public enum Lang { ZhCN, ZhTW, En, Ru, Fr, Ja }',
'    public static Lang Current = Lang.ZhCN;',
'    static readonly string[] Names = new string[] { "简体中文", "繁體中文", "English", "Русский", "Français", "日本語" };',
'    public static string LangName { get { return Names[(int)Current]; } }',
'    public static string Tag { get { return new string[] { "zhCN", "zhTW", "en", "ru", "fr", "ja" }[(int)Current]; } }',
'    public static void FromTag(string tag)',
'    {',
'        string[] tags = new string[] { "zhCN", "zhTW", "en", "ru", "fr", "ja" };',
'        for (int i = 0; i < tags.Length; i++) if (tags[i] == tag) { Current = (Lang)i; return; }',
'    }',
'    public static string Next() { Current = (Lang)(((int)Current + 1) % 6); return LangName; }',
'    static readonly Dictionary<string, string[]> Table = Build();',
'    public static string T(string zh)',
'    {',
'        if (Current == Lang.ZhCN || zh == null) return zh;',
'        string[] v;',
'        if (Table.TryGetValue(zh, out v))',
'        {',
'            string s = v[(int)Current - 1];',
'            if (!string.IsNullOrEmpty(s)) return s;',
'        }',
'        return zh;',
'    }',
'    static Dictionary<string, string[]> Build()',
'    {',
'        Dictionary<string, string[]> d = new Dictionary<string, string[]>();'
)
foreach ($l in $head) { [void]$sb.AppendLine($l) }
foreach ($r in $rows) {
    if ($r.Count -ne 6) { throw "bad row ($($r.Count) columns): $($r[0])" }
    [void]$sb.Append('        d[' + (CQ $r[0]) + '] = new string[] { ' + (CQ $r[1]) + ', ' + (CQ $r[2]) + ', ' + (CQ $r[3]) + ', ' + (CQ $r[4]) + ', ' + (CQ $r[5]) + ' };')
    [void]$sb.AppendLine()
}
[void]$sb.AppendLine('        return d;')
[void]$sb.AppendLine('    }')
[void]$sb.AppendLine('}')
[IO.File]::WriteAllText((Join-Path $root 'src\l10n.cs'), $sb.ToString(), (New-Object Text.UTF8Encoding($true)))
Write-Host "src/l10n.cs regenerated from $($rows.Count) rows" -ForegroundColor Green