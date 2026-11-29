using Assets.Members.HJH._02.Scripts.Tutorial;
using UnityEditor;
using UnityEngine;

namespace HJH.EditorTools
{
    public static class TrainingDummyFxMenu
    {
        private const string PrefabPath = "Assets/Members/HJH/05.Data/Training/TrainingDummy.prefab";
        private const string DataDir = "Assets/Members/HJH/05.Data/Training/";
        private const string Kenney = "Assets/Members/HJH/08.Effects/Sfx/Kenney/ImpactSounds/";
        private const string FlarePath = "Assets/Members/HJH/05.Data/Resources/HJH/StylizedFx/FX_HitFlare.prefab";

        [MenuItem("HJH/튜토리얼/허수아비 타격 연출 연결")]
        public static void Connect()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Fill(root.GetComponent<TrainingDummy>());
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[Dummy] 타격 연출 연결 완료");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void Fill(TrainingDummy dummy)
        {
            var so = new SerializedObject(dummy);
            so.FindProperty("kick").floatValue = 300f;
            so.FindProperty("stiffness").floatValue = 190f;
            so.FindProperty("damping").floatValue = 7f;
            so.FindProperty("strawChip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(DataDir + "M_Training_Straw.mat");
            so.FindProperty("woodChip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(DataDir + "M_Training_Wood.mat");
            so.FindProperty("breakFx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(FlarePath);
            Cue(so.FindProperty("hitSound"), 0.7f, "impactPunch_medium", 4);
            Cue(so.FindProperty("breakSound"), 1f, "impactPunch_heavy", 5);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Cue(SerializedProperty cue, float volume, string prefix, int count)
        {
            SerializedProperty clips = cue.FindPropertyRelative("clips");
            clips.arraySize = count;
            for (int i = 0; i < count; i++)
                clips.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Kenney}{prefix}_{i:000}.ogg");
            cue.FindPropertyRelative("volume").floatValue = volume;
            cue.FindPropertyRelative("maxVoices").intValue = 3;
        }
    }
}
