param([string[]]$Names = @('Osmi','QoL','ToggleableBindings','GodSeekerPlus'))
$ErrorActionPreference = 'Stop'
$managed = $env:HK_MANAGED
$src = Join-Path (Split-Path $PSScriptRoot) '.hk-candidates'
[void][Reflection.Assembly]::LoadFrom("$managed/Mono.Cecil.dll")
$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($managed)
foreach($d in Get-ChildItem "$src/expanded" -Directory){$resolver.AddSearchDirectory($d.FullName)}
$rp = [Mono.Cecil.ReaderParameters]::new()
$rp.AssemblyResolver = $resolver
function Read-Module($path) { return [Mono.Cecil.ModuleDefinition]::ReadModule($path,$rp) }
function Use-Method($t,$signature) {
  $selected = @($t.Methods | Where-Object FullName -CEQ $signature)
  if ($selected.Count -ne 1) {throw "Missing unique $signature"}
  return $m.ImportReference($selected[0])
}
function Set-Nop($i) { $i.OpCode = [Mono.Cecil.Cil.OpCodes]::Nop; $i.Operand=$null }
function Set-False($i) { $i.OpCode = [Mono.Cecil.Cil.OpCodes]::Ldc_I4_0; $i.Operand=$null }
$game=Read-Module "$managed/Assembly-CSharp.dll"
$mm=Read-Module "$managed/MonoMod.Utils.dll"
$det=Read-Module "$managed/MonoMod.RuntimeDetour.dll"
$loc=Read-Module "$managed/TeamCherry.Localization.dll"
$locHook=Read-Module "$managed/MMHOOK_TeamCherry.Localization.dll"
$on=Read-Module "$managed/MMHOOK_Assembly-CSharp.dll"
$er=$game.GetType('EventRegister')
$pool=$game.GetType('PersonalObjectPool')
$poolGetItem=$pool.Methods.Body.Instructions.Operand | Where-Object {$_ -is [Mono.Cecil.MethodReference] -and $_.FullName -eq '!0 System.Collections.Generic.List`1<StartupPool>::get_Item(System.Int32)'} | Select-Object -First 1
foreach ($n in $Names) {
 $sourceDir = if($n -eq 'ToggleableBindings'){"$src/legacy/$n"}else{"$src/expanded/$n"}
 $dest = "$PSScriptRoot/ready/$n"
 [void](New-Item -Force -ItemType Directory $dest)
 $m = Read-Module "$sourceDir/$n.dll"
 foreach ($reference in @($m.AssemblyReferences)) {
  if ($reference.Name -in 'MonoMod.Utils','MonoMod.RuntimeDetour','netstandard') {
   $reference.Version=[Reflection.AssemblyName]::GetAssemblyName("$managed/$($reference.Name).dll").Version
  }
  if($reference.Name -eq 'System.Private.CoreLib') {
   if (@($m.GetTypeReferences() | Where-Object {$_.Scope.Name -eq $reference.Name}).Count -or
       @($m.ExportedTypes | Where-Object {$_.Scope.Name -eq $reference.Name}).Count -or
       @($m.Resources | Where-Object {$_.ResourceType -eq 'AssemblyLinked'}).Count){throw 'Unexpected dependency on System.Private.CoreLib'}
   [void]$m.AssemblyReferences.Remove($reference)
  }
 }
 $typeRefs = @($m.GetTypeReferences())
 if ($n -in 'Osmi','QoL') {
  $delegateType=$typeRefs | Where-Object FullName -eq 'MonoMod.Utils.FastReflectionDelegate'
  $helper=$m.ImportReference($mm.GetType('MonoMod.Utils.FastReflectionHelper'))
  $delegateType.Namespace=''
  $delegateType.Name='FastInvoker'
  $delegateType.DeclaringType=$helper
 }
 if ($n -eq 'Osmi') {
  $match=Use-Method ($mm.GetType('MonoMod.Cil.ILPatternMatchingExt')) 'System.Boolean MonoMod.Cil.ILPatternMatchingExt::MatchLdcI4(Mono.Cecil.Cil.Instruction,System.Int32)'
  $handlers=$m.GetType('Osmi.OsmiHooks/<>c')
  foreach ($entry in 6,8) {
   $pred=$handlers.Methods | Where-Object Name -CEQ "<.cctor>b__37_$entry"
   $ins=$pred.Body.Instructions
   if ($ins[2].Operand.Name -ne 'MatchLdcR4') {throw 'Incorrect pause-value pattern'}
   $ins[1].OpCode=if($entry -eq 6){[Mono.Cecil.Cil.OpCodes]::Ldc_I4_1}else{[Mono.Cecil.Cil.OpCodes]::Ldc_I4_0}
   $ins[1].Operand=$null
   $ins[2].Operand=$match
  }
  foreach ($entry in 7,9) {
   $pred=$handlers.Methods | Where-Object Name -CEQ "<.cctor>b__37_$entry"
   $name=$pred.Body.Instructions | Where-Object {$_.OpCode.Code -eq 'Ldstr' -and $_.Operand -eq 'SetTimeScale'}
   if (!$name) {throw 'Missing time-scale pattern'}
   $name.Operand='SetPausedState'
  }
 }
 if ($n -in 'QoL','ToggleableBindings') {
  foreach ($t in $typeRefs | Where-Object {$_.Namespace -eq 'TMPro'}) {$t.Namespace='TMProOld'}
 }
 if ($n -eq 'GodSeekerPlus') {
  $old=$typeRefs|Where-Object FullName -eq 'On.Language.Language'
  $old.Namespace='On.TeamCherry.Localization'
  $old.Scope=$m.ImportReference($locHook.GetType('On.TeamCherry.Localization.Language')).Scope
  $oldCode=$typeRefs|Where-Object FullName -eq 'Language.LanguageCode'
  $oldCode.Namespace='TeamCherry.Localization'
  $oldCode.Scope=$m.ImportReference($loc.GetType('TeamCherry.Localization.LanguageCode')).Scope
  $oldDetour=$typeRefs|Where-Object FullName -eq 'MonoMod.RuntimeDetour.Detour'
  $oldDetour.Name='Hook'
  $target=$m.GetType('GodSeekerPlus.Modules.BossChallenge.P5Health').Methods | Where-Object Name -eq 'OverrideLevel'
  if($target.Parameters.Count -ne 2 -or $target.Body.Instructions.Count -ne 2){throw 'Unexpected override body'}
  $target.Parameters.RemoveAt(1)
  $start=$m.GetType('GodSeekerPlus.Modules.BossChallenge.SegmentedP5').Methods|Where-Object Name -eq 'StartSequence'
  $mode=[Mono.Cecil.ParameterDefinition]::new('sequenceIndex',[Mono.Cecil.ParameterAttributes]::None,$m.TypeSystem.Int32)
  $start.Parameters.Add($mode)
 }
 if ($n -eq 'ToggleableBindings') {
  $matchNull=Use-Method ($mm.GetType('MonoMod.Cil.ILPatternMatchingExt')) 'System.Boolean MonoMod.Cil.ILPatternMatchingExt::MatchLdnull(Mono.Cecil.Cil.Instruction)'
  $cdef=Read-Module "$managed/Mono.Cecil.dll"
  $next=Use-Method ($cdef.GetType('Mono.Cecil.Cil.Instruction')) 'Mono.Cecil.Cil.Instruction Mono.Cecil.Cil.Instruction::get_Next()'
  foreach ($kind in 'Nail','Soul','Charms') {
   $binding=$m.GetType("ToggleableBindings.VanillaBindings.${kind}Binding")
   $handler=$binding.Methods | Where-Object Name -eq 'BossSequenceController_RestoreBindings'
   $preds=$binding.NestedTypes | Where-Object Name -eq '<>c' | ForEach-Object {$_.Methods}
   $send=@($preds|Where-Object {$_.Name -like '<BossSequenceController_RestoreBindings>*' -and 'SendEvent' -cin $_.Body.Instructions.Operand})
   if($send.Count -ne 1){throw "Unexpected $kind send predicate"}
   $seq=$send[0].Body.Instructions
   $start=$seq[0]
   $ilp=$send[0].Body.GetILProcessor()
   $ilp.InsertAfter($start,$ilp.Create([Mono.Cecil.Cil.OpCodes]::Callvirt,$next))
   $ilp.InsertBefore($start,$ilp.Create([Mono.Cecil.Cil.OpCodes]::Ldarg_1))
   $ilp.InsertBefore($start,$ilp.Create([Mono.Cecil.Cil.OpCodes]::Call,$matchNull))
   $ilp.InsertBefore($start,$ilp.Create([Mono.Cecil.Cil.OpCodes]::Brtrue_S,$start))
   $ilp.InsertBefore($start,$ilp.Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4_0))
   $ilp.InsertBefore($start,$ilp.Create([Mono.Cecil.Cil.OpCodes]::Ret))
   $remove=@($handler.Body.Instructions | Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -eq 'RemoveRange'})
   if($remove.Count -ne 1 -or $remove[0].Previous.OpCode.Code -ne 'Ldc_I4_2'){throw "Unexpected $kind removed event sequence"}
   $remove[0].Previous.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldc_I4_3
  }
  $constants=$m.GetType('ToggleableBindings.TBConstants')
  if ($constants.IsPublic) {throw 'Expected internal TBConstants'}

 }
 foreach ($t in $m.GetTypes()) {
  foreach ($fn in $t.Methods) {
   if (!$fn.HasBody) {continue}
   $il=$fn.Body.GetILProcessor()
   foreach($i in @($fn.Body.Instructions)) {
    $op=$i.Operand
    if ($op -isnot [Mono.Cecil.MemberReference]) {continue}
    if ($op.Name -eq 'GetFastDelegate' -and $op.DeclaringType.FullName -eq 'MonoMod.Utils.FastReflectionHelper') {
     if ($i.Previous.OpCode.Code -ne 'Ldc_I4_1'){throw 'Unexpected GetFastDelegate argument'}
     Set-Nop $i.Previous
     $i.Operand=Use-Method ($mm.GetType('MonoMod.Utils.FastReflectionHelper')) 'MonoMod.Utils.FastReflectionHelper/FastInvoker MonoMod.Utils.FastReflectionHelper::GetFastInvoker(System.Reflection.MethodBase)'
    } elseif ($op.FullName -eq 'System.Void EventRegister::SendEvent(System.String)') {
     $il.InsertBefore($i,$il.Create([Mono.Cecil.Cil.OpCodes]::Ldnull))
     $i.Operand=Use-Method $er 'System.Void EventRegister::SendEvent(System.String,UnityEngine.GameObject)'
    } elseif ($n -eq 'ToggleableBindings' -and $op.DeclaringType.FullName -eq 'ToggleableBindings.TBConstants' -and $op.Name -eq 'get_HookManualApply') {
     Set-False $i
    } elseif ($n -eq 'ToggleableBindings' -and $op.FullName -eq 'System.Void MonoMod.RuntimeDetour.Hook::.ctor(System.Reflection.MethodBase,System.Delegate,MonoMod.RuntimeDetour.HookConfig)') {
     $i.Operand=Use-Method ($det.GetType('MonoMod.RuntimeDetour.Hook')) 'System.Void MonoMod.RuntimeDetour.Hook::.ctor(System.Reflection.MethodBase,System.Delegate,System.Boolean)'
    } elseif ($n -eq 'ToggleableBindings' -and $op.DeclaringType.FullName -eq 'EventRegister' -and $op.Name -eq 'eventRegister') {
     $dict=$er.Fields | Where-Object Name -eq '_eventRegister'
     $getter=$game.GetType('Modding.ReflectionHelper').Methods | Where-Object {$_.Name -eq 'GetField' -and $_.Parameters.Count -eq 1}
     $load=[Mono.Cecil.GenericInstanceMethod]::new($m.ImportReference($getter))
     $load.GenericArguments.Add($m.ImportReference($er))
     $load.GenericArguments.Add($m.ImportReference($dict.FieldType))
     $il.InsertBefore($i,$il.Create([Mono.Cecil.Cil.OpCodes]::Ldstr,'_eventRegister'))
     $i.OpCode=[Mono.Cecil.Cil.OpCodes]::Call
     $i.Operand=$load
     $contains=$i.Next.Next
     if($contains.Operand.Name -ne 'ContainsKey'){throw 'Unexpected EventRegister query'}
     $contains.Operand.DeclaringType=$m.ImportReference($dict.FieldType)
     $lookup=Use-Method $er 'System.Int32 EventRegister::GetEventHashCode(System.String)'
     $il.InsertBefore($contains,$il.Create([Mono.Cecil.Cil.OpCodes]::Call, $lookup))
    } elseif ($n -eq 'GodSeekerPlus' -and $op.FullName -in 'System.Void MonoMod.RuntimeDetour.ILHook::.ctor(System.Reflection.MethodBase,MonoMod.Cil.ILContext/Manipulator,MonoMod.RuntimeDetour.ILHookConfig)','System.Void MonoMod.RuntimeDetour.Hook::.ctor(System.Reflection.MethodBase,System.Reflection.MethodBase,MonoMod.RuntimeDetour.DetourConfig)') {
     $c=$i.Previous
     $ops=@()
     for ($j=0;$j -lt 6;$j++) { $ops+=$c; $c=$c.Previous }
     if (($ops.OpCode.Code -join ',') -ne 'Ldloc_0,Stfld,Ldc_I4_1,Ldloca_S,Initobj,Ldloca_S' -or $fn.Body.Variables.Count -ne 1) {throw 'Unexpected manual application pattern'}
     foreach($p in $ops){Set-Nop $p}
     Set-False $i.Previous
     $fn.Body.Variables.Clear()
     if ($op.DeclaringType.Name -eq 'ILHook') {$i.Operand=Use-Method ($det.GetType('MonoMod.RuntimeDetour.ILHook')) 'System.Void MonoMod.RuntimeDetour.ILHook::.ctor(System.Reflection.MethodBase,MonoMod.Cil.ILContext/Manipulator,System.Boolean)'}
     else {$i.Operand=Use-Method ($det.GetType('MonoMod.RuntimeDetour.Hook')) 'System.Void MonoMod.RuntimeDetour.Hook::.ctor(System.Reflection.MethodBase,System.Reflection.MethodInfo,System.Boolean)'}
    } elseif ($n -eq 'GodSeekerPlus' -and $op.FullName -eq 'StartupPool[] PersonalObjectPool::startupPool') {
     $i.Operand=$m.ImportReference(($pool.Fields|Where-Object Name -eq 'startupPool'))
     $element=$i.Next.Next
     if($element.OpCode.Code -ne 'Ldelema' -or !$poolGetItem) {throw 'Unexpected pool lookup'}
     $element.OpCode=[Mono.Cecil.Cil.OpCodes]::Callvirt
     $element.Operand=$m.ImportReference($poolGetItem)
    } elseif ($n -eq 'GodSeekerPlus' -and $op.DeclaringType.FullName -eq 'On.BossSequenceController/orig_SetupNewSequence' -and $op.Name -eq 'Invoke') {
     $il.InsertBefore($i,$il.Create([Mono.Cecil.Cil.OpCodes]::Ldarg_S,$mode))
     $i.Operand=$m.ImportReference(($on.GetType('On.BossSequenceController/orig_SetupNewSequence').Methods | Where-Object Name -eq 'Invoke'))
    }
   }
  }
 }
 if ($n -eq 'ToggleableBindings') {[void]$m.Types.Remove($constants)}
 foreach ($t in $m.GetTypes()) { foreach ($fn in $t.Methods) { if ($fn.HasBody) { foreach ($i in $fn.Body.Instructions) { if ($i.OpCode.Code -in 'Call','Callvirt','Newobj' -and $i.Operand -isnot [Mono.Cecil.IMethodSignature]) {throw "Invalid operand in $fn $i"} } } } }
 $m.Write("$dest/$n.new")
 Move-Item -Force -LiteralPath "$dest/$n.new" -Destination "$dest/$n.dll"
 $m.Dispose()
 $docsDir = if ($n -eq 'ToggleableBindings') {"$src/expanded/Toggleable Bindings"} else {$sourceDir}
 Get-ChildItem $docsDir -File | Where-Object Extension -ne '.dll' | Copy-Item -Destination $dest -Force
 "wrote $n"
}






