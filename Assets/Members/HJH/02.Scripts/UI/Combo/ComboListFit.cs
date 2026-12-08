using UnityEngine;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class ComboListFit : MonoBehaviour
    {
        [SerializeField] private RectTransform plate;
        [SerializeField] private RectTransform rows;
        [SerializeField] private GameObject body;
        [SerializeField] private float headHeight = 50f;
        [SerializeField] private float bottomPad = 16f;

        private void LateUpdate()
        {
            if (plate == null)
                return;

            float height = headHeight + 8f;
            if (body != null && body.activeSelf && rows != null)
                height = headHeight + LayoutUtility.GetPreferredHeight(rows) + bottomPad;

            if (!Mathf.Approximately(plate.sizeDelta.y, height))
                plate.sizeDelta = new Vector2(plate.sizeDelta.x, height);
        }
    }
}
