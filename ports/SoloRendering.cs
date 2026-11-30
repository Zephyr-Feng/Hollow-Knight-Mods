using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using O = Mono.Cecil.Cil.OpCodes;

class SoloRendering {
    static MethodReference FindCall(MethodDefinition method,string name) {
        return method.Body.Instructions.Select(i=>i.Operand).OfType<MethodReference>().First(m=>m.Name==name);
    }
    static void Before(MethodDefinition m,Instruction at,params Instruction[] seq) {
        foreach(var i in seq)m.Body.GetILProcessor().InsertBefore(at,i);
    }
    static void Main(string[] args) {
        var resolver=new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(args[0]);
        using(var mod=ModuleDefinition.ReadModule(args[1],new ReaderParameters{AssemblyResolver=resolver})) {
            var t=mod.GetType("HKMultiplayer.Game.Features.Skins");
            Func<string,MethodDefinition> method=n=>t.Methods.Single(m=>m.Name==n);
            Func<string,FieldDefinition> field=n=>t.Fields.Single(f=>f.Name==n);
            var late=method("LateUpdate"); var effects=method("ApplyToHeroEffects");
            // Guard the whole rendering pass, including shared materials, soul orb and hero effects.
            foreach(var m in new[]{late,method("UpdateLocal")}) {
                var first=m.Body.Instructions.First();
                Before(m,first,Instruction.Create(O.Ldarg_0),Instruction.Create(O.Ldfld,field("_session")),
                    Instruction.Create(O.Brtrue,first),Instruction.Create(O.Ret));
            }
            // The mod already tracks mesh overrides for hero effects. Include the hero and death sprites.
            foreach(var m in new[]{late,method("ApplyToDeath")}) {
                var apply=m.Body.Instructions.First(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="ApplyTo");
                var next=apply.Next;
                Before(m,next,Instruction.Create(O.Ldarg_0),Instruction.Create(O.Ldfld,field("_heroEffectsBlocked")));
                if(m==late)Before(m,next,Instruction.Create(O.Ldloc_1));
                else Before(m,next,Instruction.Create(O.Ldloc_2),Instruction.Create(O.Callvirt,FindCall(m,"GetComponent")));
                Before(m,next,Instruction.Create(O.Callvirt,FindCall(effects,"Add")),Instruction.Create(O.Pop));
            }
            var pred=FindCall(effects,".ctor");
            var renderer=((GenericInstanceType)pred.DeclaringType).GenericArguments[0];
            var clear=new MethodDefinition("ReleaseLocalRenderer",MethodAttributes.Private|MethodAttributes.Static,mod.TypeSystem.Boolean);
            t.Methods.Add(clear);
            clear.Parameters.Add(new ParameterDefinition(renderer));
            var b=clear.Body.GetILProcessor();
            var done=Instruction.Create(O.Ldc_I4_1);
            b.Emit(O.Ldarg_0);b.Emit(O.Ldnull);b.Emit(O.Call,FindCall(effects,"op_Equality"));b.Emit(O.Brtrue,done);
            b.Emit(O.Ldarg_0);b.Emit(O.Ldnull);b.Emit(O.Callvirt,FindCall(effects,"SetPropertyBlock"));b.Append(done);b.Emit(O.Ret);
            var detach=method("Detach");var entry=detach.Body.Instructions.First();
            var blocks=Instruction.Create(O.Ldarg_0);
            Before(detach,entry,Instruction.Create(O.Ldarg_0),Instruction.Create(O.Ldfld,field("_session")),Instruction.Create(O.Brfalse,entry),
                Instruction.Create(O.Ldarg_0),Instruction.Create(O.Ldfld,field("_local")),Instruction.Create(O.Brfalse,blocks),
                Instruction.Create(O.Ldarg_0),Instruction.Create(O.Ldarg_0),Instruction.Create(O.Ldfld,field("_local")),Instruction.Create(O.Call,method("RestoreShared")),
                blocks,Instruction.Create(O.Ldfld,field("_heroEffectsBlocked")),Instruction.Create(O.Ldnull),Instruction.Create(O.Ldftn,clear),
                Instruction.Create(O.Newobj,pred),Instruction.Create(O.Callvirt,FindCall(effects,"RemoveWhere")),Instruction.Create(O.Pop),
                Instruction.Create(O.Ldarg_0),Instruction.Create(O.Ldc_I4_0),Instruction.Create(O.Stfld,field("_localBlockSet")),
                Instruction.Create(O.Ldarg_0),Instruction.Create(O.Ldnull),Instruction.Create(O.Stfld,field("_sharedAppliedHash")));
            foreach(var m in new[]{late,method("ApplyToDeath"),detach})foreach(var i in m.Body.Instructions)
                if(i.OpCode.OperandType==OperandType.ShortInlineBrTarget){
                    var n=i.OpCode.Code.ToString();i.OpCode=(OpCode)typeof(OpCodes).GetField(n.Substring(0,n.Length-2)).GetValue(null);}
            mod.Write(args[2]);
        }
    }
}

