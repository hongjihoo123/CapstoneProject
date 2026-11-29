using UnityEditor;
using UnityEditor.PackageManager;

namespace Assets.Members.HJH._02.Scripts.Editor.Video
{
    public static class VideoPackageMenu
    {
        [MenuItem("HJH/영상/패키지 다시 불러오기")]
        private static void Resolve() => Client.Resolve();
    }
}
