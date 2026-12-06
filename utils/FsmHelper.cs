using System;
using HutongGames.PlayMaker;
using UnityEngine;

namespace LiveTuningHUD.Utils
{
    /// <summary>
    /// Utility methods for safely locating PlayMaker FSM components and FSM variables
    /// without throwing NullReferenceExceptions when parts are detached or missing.
    /// </summary>
    public static class FsmHelper
    {
        public static PlayMakerFSM FindFsm(GameObject go, string fsmName)
        {
            if (go == null) return null;
            PlayMakerFSM[] fsms = go.GetComponents<PlayMakerFSM>();
            if (fsms == null) return null;

            for (int i = 0; i < fsms.Length; i++)
            {
                if (fsms[i] != null && string.Equals(fsms[i].FsmName, fsmName, StringComparison.OrdinalIgnoreCase))
                {
                    return fsms[i];
                }
            }
            return null;
        }

        public static FsmFloat FindGlobalFloat(params string[] candidateNames)
        {
            if (FsmVariables.GlobalVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmFloat v = FsmVariables.GlobalVariables.FindFsmFloat(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmInt FindGlobalInt(params string[] candidateNames)
        {
            if (FsmVariables.GlobalVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmInt v = FsmVariables.GlobalVariables.FindFsmInt(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmBool FindGlobalBool(params string[] candidateNames)
        {
            if (FsmVariables.GlobalVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmBool v = FsmVariables.GlobalVariables.FindFsmBool(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmFloat FindFsmFloat(PlayMakerFSM fsm, params string[] candidateNames)
        {
            if (fsm == null || fsm.FsmVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmFloat v = fsm.FsmVariables.FindFsmFloat(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmInt FindFsmInt(PlayMakerFSM fsm, params string[] candidateNames)
        {
            if (fsm == null || fsm.FsmVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmInt v = fsm.FsmVariables.FindFsmInt(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmBool FindFsmBool(PlayMakerFSM fsm, params string[] candidateNames)
        {
            if (fsm == null || fsm.FsmVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmBool v = fsm.FsmVariables.FindFsmBool(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }
    }
}
