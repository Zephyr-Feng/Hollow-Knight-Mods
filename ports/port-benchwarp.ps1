$ErrorActionPreference = 'Stop'
$managed = Join-Path $PSScriptRoot 'game/hollow_knight_Data/Managed'
$source = Join-Path $PSScriptRoot '../.hk-candidates/expanded/Benchwarp'
$out = Join-Path $PSScriptRoot 'ready/Benchwarp'
New-Item -ItemType Directory -Force -Path $out | Out-Null
Add-Type -Path (Join-Path $managed 'Mono.Cecil.dll')
$reader = [Mono.Cecil.AssemblyDefinition]
$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($managed)
$params = [Mono.Cecil.ReaderParameters]::new()
$params.AssemblyResolver = $resolver
$bench = $reader::ReadAssembly((Join-Path $source 'Benchwarp.dll'), $params)
$game = $reader::ReadAssembly((Join-Path $managed 'Assembly-CSharp.dll'))
$local = $reader::ReadAssembly((Join-Path $managed 'TeamCherry.Localization.dll'))
$hooks = $reader::ReadAssembly((Join-Path $managed 'MMHOOK_TeamCherry.Localization.dll'))
$oldEnum = $game.MainModule.GetType('Language.LanguageCode')
$newEnum = $local.MainModule.GetType('TeamCherry.Localization.LanguageCode')
foreach ($field in $oldEnum.Fields | Where-Object HasConstant) {
    $target = $newEnum.Fields | Where-Object Name -eq $field.Name
    if ($null -eq $target -or $target.Constant -ne $field.Constant) { throw "Language enum mismatch: $($field.Name)" }
}
$types = @($bench.MainModule.GetTypeReferences())
foreach ($type in $types) {
    if ($type.FullName -in 'Language.Language','Language.LanguageCode') {
        $target = $local.MainModule.GetType(('TeamCherry.Localization.' + $type.Name))
        $type.Scope = $bench.MainModule.ImportReference($target).Scope
        $type.Namespace = 'TeamCherry.Localization'
    } elseif ($type.FullName -eq 'On.Language.Language') {
        $target = $hooks.MainModule.GetType('On.TeamCherry.Localization.Language')
        $type.Scope = $bench.MainModule.ImportReference($target).Scope
        $type.Namespace = 'On.TeamCherry.Localization'
    }
}
$send = $game.MainModule.GetType('EventRegister').Methods | Where-Object {
    $_.Name -eq 'SendEvent' -and $_.Parameters.Count -eq 2 -and $_.Parameters[0].ParameterType.FullName -eq 'System.String'
}
if (!$send.Parameters[1].IsOptional -or $null -ne $send.Parameters[1].Constant) { throw 'Unexpected event API' }
$patched = 0
foreach ($type in $bench.MainModule.GetTypes()) {
    foreach ($method in $type.Methods | Where-Object HasBody) {
        foreach ($site in @($method.Body.Instructions | Where-Object { $_.Operand.FullName -eq 'System.Void EventRegister::SendEvent(System.String)' })) {
            if ($site.Previous.OpCode.Name -ne 'ldstr') { throw 'Unexpected event call site' }
            $il = $method.Body.GetILProcessor()
            $il.InsertBefore($site, $il.Create([Mono.Cecil.Cil.OpCodes]::Ldnull))
            $site.Operand = $bench.MainModule.ImportReference($send)
            $patched++
        }
    }
}
if ($patched -ne 1) { throw "Unexpected event call count $patched" }
$bench.Write((Join-Path $out 'Benchwarp.dll'))
Copy-Item -LiteralPath (Join-Path $source 'README.md') -Destination $out
