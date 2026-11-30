param([Parameter(Mandatory)][string]$Managed,[Parameter(Mandatory)][string]$InputDll,[Parameter(Mandatory)][string]$OutputDll)
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $Managed 'Mono.Cecil.dll')
$resolver=[Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($Managed)
$resolver.AddSearchDirectory((Resolve-Path '.hk-candidates/expanded/Satchel'))
$params=[Mono.Cecil.ReaderParameters]::new()
$params.AssemblyResolver=$resolver
$mod=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path $InputDll),$params)
$cinema=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $Managed 'TeamCherry.Cinematics.dll'),$params)
$hooks=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $Managed 'MMHOOK_TeamCherry.Cinematics.dll'),$params)
$changes=0
foreach ($type in @($mod.MainModule.GetTypeReferences())) {
    $destination=switch ($type.FullName) {
        'XB1CinematicVideoPlayer' {$cinema.MainModule.GetType('TeamCherry.Cinematics.EmbeddedCinematicVideoPlayer')}
        'On.XB1CinematicVideoPlayer' {$hooks.MainModule.GetType('On.TeamCherry.Cinematics.EmbeddedCinematicVideoPlayer')}
        'CinematicVideoPlayerConfig' {$cinema.MainModule.GetType('TeamCherry.Cinematics.CinematicVideoPlayerConfig')}
        'CinematicVideoReference' {$cinema.MainModule.GetType('TeamCherry.Cinematics.CinematicVideoReference')}
    }
    if ($destination) {
        $type.Name=$destination.Name
        $type.Namespace=$destination.Namespace
        $type.Scope=$mod.MainModule.ImportReference($destination).Scope
        $changes++
    }
}
if ($changes -ne 4) {throw 'Unexpected source cinematic references'}
$mod.Write([IO.Path]::GetFullPath($OutputDll))
