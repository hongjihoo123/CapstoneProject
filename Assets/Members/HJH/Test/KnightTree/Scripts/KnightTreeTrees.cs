using System.Collections;
using System.Reflection;
using Assets.Members.HJH._02.Scripts.UI;
using Members.KYR._01.Scripts.Enchant.So;
using UnityEngine;

namespace Assets.Members.HJH.TEST.KnightTree
{
    public static class KnightTreeScreens
    {
        public const string Prefix = "kt_";
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

#if UNITY_EDITOR
        private static void AddAxeIcons(SkillTreeScreen screen, IList nodeIcons)
        {
            var axe = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Members/HJH/05.Data/SkillNodes/icon_axe.png");
            if (axe == null)
                return;

            for (int i = 0; i < nodeIcons.Count; i++)
            {
                object icon = nodeIcons[i];
                FieldInfo sprite = icon.GetType().GetField("sprite", Any);
                var current = (Sprite)sprite.GetValue(icon);
                string name = (string)icon.GetType().GetField("name", Any).GetValue(icon);
                if (!name.StartsWith(Prefix) || current == null || current.name != "icon_pistol" && current.name != "icon_bullet")
                    continue;
                sprite.SetValue(icon, axe);
                nodeIcons[i] = icon;
            }

            var tabs = (IList)typeof(SkillTreeScreen).GetField("tabIcons", Any).GetValue(screen);
            object tab = System.Activator.CreateInstance(tabs.GetType().GetGenericArguments()[0]);
            tab.GetType().GetField("name", Any).SetValue(tab, Prefix + "평타");
            tab.GetType().GetField("sprite", Any).SetValue(tab, axe);
            tabs.Add(tab);
        }
#endif

        public static SkillTreeScreen Prepare(SkillTreeScreen prefab, EnchantTree elements)
        {
            var holder = new GameObject("KnightTreeScreenHolder");
            holder.SetActive(false);
            SkillTreeScreen clone = Object.Instantiate(prefab, holder.transform);
            clone.name = prefab.name;

            typeof(SkillTreeScreen).GetField("elementTree", Any).SetValue(clone, elements);

            var icons = (IList)typeof(SkillTreeScreen).GetField("nodeIcons", Any).GetValue(clone);
            int count = icons.Count;
            for (int i = 0; i < count; i++)
            {
                object icon = icons[i];
                FieldInfo name = icon.GetType().GetField("name", Any);
                name.SetValue(icon, Prefix + ((string)name.GetValue(icon)).Replace("skill", "sk"));
                icons.Add(icon);
            }
#if UNITY_EDITOR
            AddAxeIcons(clone, icons);
#endif
            return clone;
        }
    }
}
