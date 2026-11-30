param([string]$SourceDll,[string]$OutputDll,[string]$Cecil,[string]$Managed)
$ErrorActionPreference = 'Stop'
Add-Type -Path $Cecil
$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($Managed)
foreach ($dir in [IO.Directory]::GetDirectories((Join-Path $Managed 'Mods'))) { $resolver.AddSearchDirectory($dir) }
$reader = [Mono.Cecil.ReaderParameters]::new()
$reader.AssemblyResolver = $resolver
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($SourceDll,$reader)
$type = $module.GetType('HKMultiplayer.Game.Features.Skins')
$method = $type.Methods.Where({$_.Name -eq 'LateUpdate'})[0]
$code = $method.Body.Instructions
$start = $code.Where({$_.Operand.Name -eq '_local'})[0].Previous
$clear = $code.Where({$_.Operand.Name -eq '_localBlockSet' -and $_.OpCode.Name -eq 'ldfld'})[0].Previous
if ($start.OpCode.Name -ne 'ldarg.0' -or $start.Next.Next.Operand -ne $clear -or $clear.OpCode.Name -ne 'ldarg.0') {throw 'Unexpected local skin branch'}
$il = $method.Body.GetILProcessor()
$op = [Mono.Cecil.Cil.OpCodes]
$il.InsertBefore($start,$il.Create($op::Ldarg_0))
$il.InsertBefore($start,$il.Create($op::Ldfld,$type.Fields.Where({$_.Name -eq '_session'})[0]))
$il.InsertBefore($start,$il.Create($op::Brfalse,$clear))
$module.Write($OutputDll)
$module.Dispose()
$check = [Mono.Cecil.ModuleDefinition]::ReadModule($OutputDll)
$body = $check.GetType($type.FullName).Methods.Where({$_.Name -eq 'LateUpdate'})[0].Body.Instructions
$session = $body.Where({$_.Operand.Name -eq '_session'})[0]
if ($session.Next.OpCode.Name -ne 'brfalse' -or $session.Next.Operand.Next.Operand.Name -ne '_localBlockSet' -or $session.Next.Next.Next.Operand.Name -ne '_local') {throw 'Offline/online branch verification failed'}
foreach ($i in $body.Where({$_.OpCode.OperandType -eq 'ShortInlineBrTarget'})) {
 $distance = $i.Operand.Offset - $i.Next.Offset
 if ($distance -lt -128 -or $distance -gt 127) {throw 'Invalid short branch'}
}
$check.Dispose()
