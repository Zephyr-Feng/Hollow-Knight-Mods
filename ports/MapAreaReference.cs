using System.Collections.Generic;
using MonoMod.Cil;
using UnityEngine;
public static class MapAreaReference {
    static readonly Dictionary<string,GameObject> current = new Dictionary<string,GameObject>();
    public static GameObject Read(string name) { return current[name]; }
    public static int Emit(ILCursor cursor, GameObject area) {
        current[area.name] = area;
        cursor.EmitLdstr(area.name);
        cursor.EmitCall(typeof(MapAreaReference).GetMethod("Read"));
        return 0;
    }
}
