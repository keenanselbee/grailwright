using System;
using Awaken.TG.Main.AI.Movement.Controllers;
using HarmonyLib;
using UnityEngine;

namespace SoulAndService
{
    internal static class NpcVisualRoot
    {
        private static readonly Func<NpcController, GameObject> Getter = CreateGetter();

        private static Func<NpcController, GameObject> CreateGetter()
        {
            var method = AccessTools.PropertyGetter(typeof(NpcController), "AlivePrefab");
            if (method == null || method.ReturnType != typeof(GameObject))
            {
                throw new MissingMethodException(typeof(NpcController).FullName, "get_AlivePrefab");
            }
            return (Func<NpcController, GameObject>)Delegate.CreateDelegate(
                typeof(Func<NpcController, GameObject>), method);
        }

        internal static GameObject GetAlivePrefab(NpcController controller)
        {
            return controller == null ? null : Getter(controller);
        }
    }
}
