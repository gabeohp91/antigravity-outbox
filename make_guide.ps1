# Generate AGENT_GUIDE.md from AGENT_GUIDE.template.md + the current source files. Run again after editing any .cs file.
# Tạo AGENT_GUIDE.md từ AGENT_GUIDE.template.md + mã nguồn hiện tại. Chạy lại mỗi khi sửa tệp .cs.
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$t = [IO.File]::ReadAllText((Join-Path $here 'AGENT_GUIDE.template.md'))
foreach ($name in 'AntigravityOutbox.cs', 'outbox.cs') {
    $src = [IO.File]::ReadAllText((Join-Path $here $name)).TrimEnd()
    # Three backticks in a row would break the code fence. / Ba dấu backtick liền nhau sẽ phá khối mã trong md.
    if ($src.Contains(([string][char]96) * 3)) { throw "$name contains three backticks in a row / chứa ba dấu backtick liền nhau" }
    $t = $t.Replace("{{FILE:$name}}", $src.Replace("`r`n", "`n"))
}
$out = Join-Path $here 'AGENT_GUIDE.md'
[IO.File]::WriteAllText($out, $t.Replace("`r`n", "`n"), (New-Object Text.UTF8Encoding $false))
"AGENT_GUIDE.md: $((Get-Item $out).Length) bytes"
