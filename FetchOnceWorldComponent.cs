using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RimWorld.Planet;
using Verse;
#pragma warning disable IDE0130

namespace MGLib
{
    public abstract class FetchOnceWorldComponent<T> : WorldComponent where T : WorldComponent
    {
        private static T _instance;

        protected FetchOnceWorldComponent(World world) : base(world)
        {
        }

        public static T GetComp()
        {
            _instance ??= Find.World.GetComponent<T>();
            return _instance;
        }

        internal static void ClearCache()
        {
            _instance = null;
        }
    }

    [HarmonyPatch(typeof(World), nameof(World.FinalizeInit))]
    internal static class FetchOnceWorldComponent_ClearCachePatch
    {
        private static List<Action> _clearActions;

        private static List<Action> BuildClearActions()
        {
            var actions = new List<Action>();
            var baseType = typeof(FetchOnceWorldComponent<>);
            foreach (var type in typeof(WorldComponent).AllSubclassesNonAbstract())
            {
                var cur = type.BaseType;
                while (cur != null && cur != typeof(object))
                {
                    if (cur.IsGenericType && cur.GetGenericTypeDefinition() == baseType)
                    {
                        var clearMethod = cur.GetMethod("ClearCache",
                            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                        if (clearMethod != null)
                            actions.Add((Action)Delegate.CreateDelegate(typeof(Action), clearMethod));
                        break;
                    }

                    cur = cur.BaseType;
                }
            }

            return actions;
        }

        public static void Prefix()
        {
            _clearActions ??= BuildClearActions();
            foreach (var clear in _clearActions)
                clear();
        }
    }
}