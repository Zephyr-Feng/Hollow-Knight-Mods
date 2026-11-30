using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class HudPatch {
 static Instruction At(MethodDefinition m, int offset) { return m.Body.Instructions.Single(i=>i.Offset==offset); }
 static void Before(MethodDefinition m, Instruction target, params Instruction[] code) {
  var il=m.Body.GetILProcessor(); foreach(var i in code)il.InsertBefore(target,i);
 }
 static MethodReference Ref(ModuleDefinition m,string sig) {return (MethodReference)m.GetMemberReferences().First(x=>x.FullName==sig);}
 static void Main(string[] args) {
  var resolver=new DefaultAssemblyResolver();resolver.AddSearchDirectory(args[0]);
  foreach(var dir in Directory.GetDirectories(Path.Combine(args[0],"Mods")))resolver.AddSearchDirectory(dir);
  var rp=new ReaderParameters{AssemblyResolver=resolver};
  var mp=ModuleDefinition.ReadModule(args[1],rp);
  var skins=mp.GetType("HKMultiplayer.Game.Features.Skins");
  var tex=skins.Methods.Single(m=>m.Name=="TextureOf");
  var repair=At(tex,0xfa);var skip=At(tex,0x103);
  if(repair.OpCode!=OpCodes.Ldloc_0 || skip.OpCode!=OpCodes.Ldloc_0)throw new Exception("Unexpected repair layout");
  var skin=skins.NestedTypes.Single(t=>t.Name=="Skin");
  var path=Ref(mp,"System.String System.IO.Path::Combine(System.String,System.String)");
  // Only pre-adapted local HUDs carry this marker. Other local and remote sheets keep normal handling.
  Before(tex,repair,
   Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,skins.Fields.Single(f=>f.Name=="_local")),Instruction.Create(OpCodes.Bne_Un,repair),
   Instruction.Create(OpCodes.Ldarg_2),Instruction.Create(OpCodes.Ldstr,"Hud.png"),Instruction.Create(OpCodes.Call,Ref(mp,"System.Boolean System.String::op_Equality(System.String,System.String)")),Instruction.Create(OpCodes.Brfalse,repair),
   Instruction.Create(OpCodes.Call,skins.Methods.Single(m=>m.Name=="get_SkinsFolder")),Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Ldfld,skin.Fields.Single(f=>f.Name=="Name")),
   Instruction.Create(OpCodes.Call,path),Instruction.Create(OpCodes.Ldstr,"HUD-layout-12620.txt"),Instruction.Create(OpCodes.Call,path),Instruction.Create(OpCodes.Call,Ref(mp,"System.Boolean System.IO.File::Exists(System.String)")),Instruction.Create(OpCodes.Brtrue,skip));
  // A valid local HUD also replaces materials previously assigned by Custom Knight.
  var shared=skins.Methods.Single(m=>m.Name=="ApplyShared");var check=At(shared,0x1e4);
  Before(shared,check,Instruction.Create(OpCodes.Ldloc,shared.Body.Variables[9]),Instruction.Create(OpCodes.Ldstr,"Hud.png"),Instruction.Create(OpCodes.Call,Ref(mp,"System.Boolean System.String::op_Equality(System.String,System.String)")),Instruction.Create(OpCodes.Brfalse,check),
   Instruction.Create(OpCodes.Ldloc,shared.Body.Variables[12]),Instruction.Create(OpCodes.Ldloc,shared.Body.Variables[10]),Instruction.Create(OpCodes.Call,Ref(mp,"System.Boolean UnityEngine.Object::op_Inequality(UnityEngine.Object,UnityEngine.Object)")),Instruction.Create(OpCodes.Brtrue,At(shared,0x203)));
  // Insertions can move existing short-branch destinations out of range.
  foreach(var m in new[]{tex,shared})foreach(var i in m.Body.Instructions)if(i.OpCode.OperandType==OperandType.ShortInlineBrTarget){var name=i.OpCode.Code.ToString();i.OpCode=(OpCode)typeof(OpCodes).GetField(name.Substring(0,name.Length-2)).GetValue(null);}
  mp.Write(Path.Combine(args[3],"HKMultiplayer.dll"));
  var ck=ModuleDefinition.ReadModule(args[2],rp);var apply=ck.GetType("CustomKnight.Skinable_Sprite").Methods.Single(m=>m.Name=="ApplyTexture");var start=At(apply,0xd);
  // An absent scene sprite has no pixels-per-unit yet; skip it without aborting the other skinables.
  Before(apply,start,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,(MethodReference)At(apply,1).Operand),Instruction.Create(OpCodes.Ldfld,(FieldReference)At(apply,0x41).Operand),Instruction.Create(OpCodes.Ldnull),Instruction.Create(OpCodes.Call,Ref(ck,"System.Boolean UnityEngine.Object::op_Equality(UnityEngine.Object,UnityEngine.Object)")),Instruction.Create(OpCodes.Brfalse,start),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Callvirt,ck.GetType("CustomKnight.Skinable").Methods.Single(m=>m.Name=="SaveDefaultTexture")),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,(MethodReference)At(apply,1).Operand),Instruction.Create(OpCodes.Ldfld,(FieldReference)At(apply,0x41).Operand),Instruction.Create(OpCodes.Ldnull),Instruction.Create(OpCodes.Call,Ref(ck,"System.Boolean UnityEngine.Object::op_Equality(UnityEngine.Object,UnityEngine.Object)")),Instruction.Create(OpCodes.Brtrue,At(apply,0x55)));
  ck.Write(Path.Combine(args[3],"CustomKnight.dll"));
 }
}
