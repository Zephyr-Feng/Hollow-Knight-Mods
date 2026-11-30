using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class Port {
    static IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> roots) {
        foreach (var t in roots) {
            yield return t;
            foreach (var child in Types(t.NestedTypes)) yield return child;
        }
    }
    static bool Owned(TypeReference tr) {
        var s = tr.Scope == null ? "" : tr.Scope.Name;
        return !(s == "mscorlib" || s == "netstandard" || s == "System" || s.StartsWith("System."));
    }
    static object Resolve(MemberReference mr) {
        try {
            if (mr is TypeReference) return ((TypeReference)mr).Resolve();
            if (mr is MethodReference) return ((MethodReference)mr).Resolve();
            if (mr is FieldReference) return ((FieldReference)mr).Resolve();
        } catch (AssemblyResolutionException) {}
        return null;
    }
    static void Main(string[] args) {
        string mode = args[0], managed = Path.GetFullPath(args[1]), input=Path.GetFullPath(args[2]);
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(managed);
        resolver.AddSearchDirectory(Path.GetDirectoryName(input));
        foreach (string dir in Directory.GetDirectories(".hk-candidates/expanded")) resolver.AddSearchDirectory(Path.GetFullPath(dir));
        var rp = new ReaderParameters { AssemblyResolver=resolver };
        var mod = ModuleDefinition.ReadModule(input,rp);
        if(mode=="own") {
            foreach(var t in Types(mod.Types).Where(t=>t.FullName.Contains(args[3]))) {
                Console.WriteLine("TYPE {0} : {1}",t.FullName,t.BaseType);
                foreach(var m in t.Methods) Console.WriteLine(m.FullName);
                foreach(var f in t.Fields) Console.WriteLine(f.FullName);
            }
            return;
        }
        var candidates = new Dictionary<string,List<TypeDefinition>>();
        foreach(var dll in Directory.GetFiles(managed,"*.dll")) {
            string name = Path.GetFileNameWithoutExtension(dll);
            if (!(name.StartsWith("Assembly-") || name.StartsWith("TeamCherry.") || name.StartsWith("MMHOOK_") || name=="Unity.TextMeshPro" || name=="UnityEngine.UI" || name=="PlayMaker" || name.StartsWith("UnityEngine."))) continue;
            var asm = resolver.Resolve(new AssemblyNameReference(name,new Version(0,0,0,0)));
            foreach (var type in Types(asm.MainModule.Types)) {
                List<TypeDefinition> options;
                if (!candidates.TryGetValue(type.FullName,out options)) candidates[type.FullName]=options=new List<TypeDefinition>();
                options.Add(type);
            }
        }
        if (mode=="list") {
            foreach (var t in candidates.Values.SelectMany(i=>i).Where(t=>t.FullName.Contains(args[3]))) {
                Console.WriteLine("TYPE {0} ({1})", t.FullName,t.Module.Name);
                foreach(var m in t.Methods) Console.WriteLine(m.FullName);
                foreach(var f in t.Fields) Console.WriteLine(f.FullName);
            }
            return;
        }
        if (mode=="il") {
            foreach(var t in Types(mod.Types)) foreach(var m in t.Methods.Where(m=>m.HasBody)) {
                if (m.FullName.Contains(args[3]) || m.Body.Instructions.Any(i=>i.Operand!=null && i.Operand.ToString().Contains(args[3]))) {
                    Console.WriteLine("METHOD "+m.FullName);
                    foreach(var v in m.Body.Variables) Console.WriteLine("LOCAL "+v+" "+v.VariableType);
                    foreach(var i in m.Body.Instructions) Console.WriteLine(i);
                }
            }
            return;
        }
        var refs=mod.GetTypeReferences().ToList();
        int count=0;
        foreach(var tr in refs.Where(Owned).OrderBy(t=>t.IsNested)) {
            if(mode=="write" && tr.FullName=="UnityEngine.UI.InputField/SubmitEvent" && (mod.Name=="Satchel.dll" || mod.Name=="MagicUI.dll")) {
                tr.Name="EndEditEvent";
                if(Resolve(tr)==null) throw new Exception(tr.FullName);
                continue;
            }
            if (Resolve(tr)!=null) continue;
            if(mode=="write" && mod.Name=="Satchel.dll") {
                if(tr.Namespace=="TMPro" && tr.Scope.Name=="Assembly-CSharp") tr.Namespace="TMProOld";
                if(tr.FullName=="Encryption") tr.Namespace="TeamCherry.SharedUtils";
            }
            List<TypeDefinition> options;
            if (!candidates.TryGetValue(tr.FullName,out options) || options.Count!=1) {
                Console.WriteLine("MISSING TYPE {0} ({1})",tr.FullName,tr.Scope);
                continue;
            }
            var target=options[0];
            Console.WriteLine("MOVE "+tr.FullName+" to "+target.Module.Name);
            if (!tr.IsNested) tr.Scope=mod.ImportReference(target).Scope;
            if (Resolve(tr)==null) Console.WriteLine("FAILED MOVE "+tr.FullName);
            count++;
        }
        if (mode=="write" && mod.Name=="Satchel.dll" && args.Length==5) {
            var bridge=ModuleDefinition.ReadModule(args[4],rp).GetType("Satchel.Compatibility.HeroVibrationBridge");
            var wrappers=mod.GetType("Satchel.Reflected.HeroControllerR");
            foreach(string name in new[]{"softLandVibration","wallJumpVibration","dashVibration","shadowDashVibration","doubleJumpVibration","wallSlideVibrationPlayer"})
                foreach(bool getter in new[]{true,false}) {
                    var method=wrappers.Methods.Single(x=>x.Name==(getter?"get_":"set_")+name);
                    var il=method.Body.GetILProcessor();
                    if(!method.Body.Instructions.Any(i=> i.Operand is FieldReference && ((FieldReference)i.Operand).Name==name))
                        throw new Exception(method.FullName);
                    method.Body.Instructions.Clear();
                    bool wall=name=="wallSlideVibrationPlayer";
                    if(!wall) il.Emit(OpCodes.Ldstr,name=="dashVibration"?"airDashVibration":name);
                    if(!getter) il.Emit(OpCodes.Ldarg_0);
                    var handler=bridge.Methods.Single(x=>x.Name==(getter?"Read":"Write")+(wall?"WallSlide":""));
                    il.Emit(OpCodes.Call,mod.ImportReference(handler));
                    il.Emit(OpCodes.Ret);
                }
        }
        if (mode=="write" && mod.Name=="AdditionalMaps.dll") {
            foreach(var t in Types(mod.Types)) foreach(var m in t.Methods.Where(m=>m.HasBody)) {
                var il=m.Body.GetILProcessor();
                if(m.Name=="<IlPositionCompass>b__27_4") {
                    var old=m.Body.Instructions.Single(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="MatchLdnull");
                    var match=((MethodReference)old.Operand).DeclaringType.Resolve().Methods.Single(x=>x.Name=="MatchCall" &&
                        x.Parameters.Count==3 && x.Parameters[1].ParameterType.FullName=="System.String" && x.Parameters[2].ParameterType.FullName=="System.String");
                    il.InsertBefore(old,il.Create(OpCodes.Ldstr,"UnityEngine.Object"));
                    il.InsertBefore(old,il.Create(OpCodes.Ldstr,"op_Implicit"));
                    old.Operand=mod.ImportReference(match);
                }
                bool added=false;
                foreach(var i in m.Body.Instructions.ToArray()) {
                    if(i.OpCode==OpCodes.Ldstr && (string)i.Operand=="op_Equality" && (m.Name=="IlWorldMap" || m.Name=="IlPositionCompass")) {
                        var op=i.Previous.Previous.Previous;
                        var original=op.Operand as FieldReference;
                        if(op.OpCode!=OpCodes.Ldsfld || original==null || original.Name!="Callvirt" || i.Previous.Previous.Operand.ToString()!="System.String")
                            throw new Exception(i.ToString());
                        op.Operand=mod.ImportReference(original.DeclaringType.Resolve().Fields.Single(f=>f.Name=="Call"));
                    }
                    var mr=i.Operand as MemberReference;
                    if(mr==null) continue;
                    var dt=mr.DeclaringType;
                    if(dt==null) continue;
                    if(dt.FullName=="SFCore.Utils.FsmUtil" && (mr.Name=="RemoveAction" || mr.Name=="ChangeTransition")) {
                        var old=(MethodReference)mr;
                        var form=dt.Resolve().Methods.Single(x=>x.Name==old.Name && x.Parameters.Select(p=>p.ParameterType.FullName).SequenceEqual(old.Parameters.Select(p=>p.ParameterType.FullName)));
                        if(form.ReturnType.FullName!="System.Boolean") throw new Exception(form.FullName);
                        i.Operand=mod.ImportReference(form);
                        il.InsertAfter(i,il.Create(OpCodes.Pop)); added=true;
                    } else if(dt.FullName=="MonoMod.Cil.ILLabel" && mr.Name=="Target") {
                        bool read=i.OpCode==OpCodes.Ldfld;
                        if(!read && i.OpCode!=OpCodes.Stfld) throw new Exception(i.ToString());
                        i.OpCode=OpCodes.Callvirt;
                        i.Operand=mod.ImportReference(dt.Resolve().Methods.Single(x=>x.Name==(read?"get_Target":"set_Target")));
                    } else if(dt.FullName=="MonoMod.Cil.ILCursor" && mr.Name=="EmitReference") {
                        if(i.Previous.OpCode!=OpCodes.Ldfld || i.Previous.Previous.OpCode!=OpCodes.Ldloc_S ||
                           !((VariableDefinition)i.Previous.Previous.Operand).VariableType.IsValueType) throw new Exception(i.ToString());
                        i.Previous.Previous.OpCode=OpCodes.Ldloca_S;
                        i.Previous.OpCode=OpCodes.Ldflda;
                        var orig=(GenericInstanceMethod)mr;
                        var g=new GenericInstanceMethod(mod.ImportReference(dt.Resolve().Methods.Single(x=>x.Name=="EmitReference" && x.Parameters[0].ParameterType.IsByReference)));
                        g.GenericArguments.Add(orig.GenericArguments[0]); i.Operand=g;
                    }
                }
                if(added) foreach(var i in m.Body.Instructions.Where(x=>x.OpCode.OperandType==OperandType.ShortInlineBrTarget)) {
                    string name=i.OpCode.Code.ToString().Replace("_S","");
                    i.OpCode=(OpCode)typeof(OpCodes).GetField(name).GetValue(null);
                }
            }
        }
        Console.WriteLine("MOVED "+count);
        foreach(var mr in mod.GetMemberReferences().Where(m=>Owned(m.DeclaringType))) {
            if (Resolve(mr)==null) Console.WriteLine("MISSING MEMBER "+mr.FullName);
        }
        if(mode=="write") mod.Write(args[3]);
    }
}
