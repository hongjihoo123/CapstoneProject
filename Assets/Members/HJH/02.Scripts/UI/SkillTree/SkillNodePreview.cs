using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public sealed class SkillNodePreview : MonoBehaviour
    {
        public const string Folder = "HJH/NodePreview";

        [SerializeField] private SkillTreeScreen screen;
        [SerializeField] private RawImage view;
        [SerializeField] private TMP_Text caption;
        [SerializeField] private VideoPlayer video;

        private FieldInfo _selected;
        private RenderTexture _target;
        private string _shown;

        private void Awake()
        {
            _selected = typeof(SkillTreeScreen).GetField("_selected", BindingFlags.Instance | BindingFlags.NonPublic);
            _target = new RenderTexture(480, 270, 0);
            video.targetTexture = _target;
            view.texture = _target;
        }

        private void OnEnable() => _shown = null;

        private void OnDestroy()
        {
            if (_target != null)
                _target.Release();
        }

        private void Update()
        {
            var id = (string)_selected.GetValue(screen);
            if (id == _shown)
                return;
            _shown = id;

            string path = Clip(id);
            view.enabled = path != null;
            caption.enabled = path != null;
            video.Stop();
            if (path == null)
                return;
            video.url = path;
            video.Play();
        }

        private static string Clip(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            string key = id.StartsWith("kt_") || id.StartsWith("sn_") ? id.Substring(3) : id;
            string path = Path.Combine(Application.streamingAssetsPath, Folder, key + ".mp4");
            return File.Exists(path) ? path : null;
        }
    }
}
