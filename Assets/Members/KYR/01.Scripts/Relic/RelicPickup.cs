using System.Collections.Generic;
using Members.KYR._01.Scripts.Currency;
using Members.KYR._01.Scripts.Interaction;
using TMPro;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic
{
    public class RelicPickup : MonoBehaviour, IInteractable
    {
        private static readonly List<RelicPickup> Active = new();
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private const int CircleSegments = 48;

        [SerializeField] private RelicSo relic;
        [SerializeField, Min(0)] private int price;
        [SerializeField] private float interactRadius = 2f;

        [Header("Visual")]
        [SerializeField] private Transform billboard;
        [SerializeField] private Renderer icon;
        [SerializeField] private Renderer glow;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Light glowLight;
        [SerializeField] private float glowIntensity = 0.75f;
        [SerializeField] private float bobHeight = 0.12f;
        [SerializeField] private float bobSpeed = 2.2f;
        [SerializeField] private float pulseSpeed = 3f;
        [SerializeField] private float highlightScale = 1.18f;
        [SerializeField, Range(0.3f, 0.5f)] private float iconCircle = 0.47f;
        [SerializeField, Range(30, 100)] private int detailSize = 60;

        private MaterialPropertyBlock _block;
        private Vector3 _billboardRest;
        private Vector3 _billboardScale;
        private float _scale = 1f;
        private bool _highlighted;
        private string _prompt;
        private Mesh _disc;

        public static IReadOnlyList<RelicPickup> All => Active;
        public RelicSo Relic => relic;
        public int Price => price;

        public Vector3 Position => transform.position;
        public float Radius => interactRadius;
        public bool CanInteract => relic != null;

        public string Prompt
        {
            get
            {
                string key = $"<color=#FFD36B>{PlayerInteractor.KeyLabel}</color>  ";
                if (price > 0)
                    return key + "구매";

                RelicInventory inventory = RelicInventory.Current;
                if (inventory != null && inventory.Has(relic))
                    return "이미 가진 유물";
                if (inventory != null && inventory.IsFull)
                    return key + "교체";
                return key + "획득";
            }
        }

        public static bool Contains(RelicSo target)
        {
            foreach (RelicPickup pickup in Active)
            {
                if (pickup != null && pickup.relic == target)
                    return true;
            }

            return false;
        }

        private void Awake()
        {
            if (billboard != null)
            {
                _billboardRest = billboard.localPosition;
                _billboardScale = billboard.localScale;
            }

            if (label != null)
                label.alpha = 0f;
        }

        private void OnEnable()
        {
            Active.Add(this);
            PlayerInteractor.Register(this);
            if (GameBootstrap.Currency != null)
                GameBootstrap.Currency.OnChanged += HandleCurrencyChanged;
            Refresh();
        }

        private void OnDisable()
        {
            Active.Remove(this);
            PlayerInteractor.Unregister(this);
            if (GameBootstrap.Currency != null)
                GameBootstrap.Currency.OnChanged -= HandleCurrencyChanged;
        }

        private void OnDestroy()
        {
            if (_disc != null)
                Destroy(_disc);
        }

        public void Set(RelicSo incoming, int newPrice = 0)
        {
            relic = incoming;
            price = Mathf.Max(0, newPrice);
            _prompt = null;

            if (relic == null)
            {
                Destroy(gameObject);
                return;
            }

            Refresh();
        }

        public void Interact() => RelicInventory.Current?.TryPickup(this);

        public void SetHighlighted(bool highlighted, string prompt)
        {
            if (_highlighted == highlighted && _prompt == prompt)
                return;

            _highlighted = highlighted;
            _prompt = prompt;
            RefreshLabel();
        }

        private void HandleCurrencyChanged(CurrencyType type, int _)
        {
            if (type == CurrencyType.RunGold && price > 0)
                RefreshLabel();
        }

        private void Refresh()
        {
            RefreshLabel();
            if (relic == null)
                return;

            Color color = RelicText.RarityColor(relic.Rarity);
            Tint(glow, color * glowIntensity);
            if (glowLight != null)
                glowLight.color = color;

            if (icon == null)
                return;

            _block ??= new MaterialPropertyBlock();
            icon.GetPropertyBlock(_block);
            _block.SetColor(TintId, Color.white);
            Texture texture = relic.Icon != null ? relic.Icon.texture : null;
            if (texture != null)
                _block.SetTexture(MainTexId, texture);
            icon.SetPropertyBlock(_block);
            icon.enabled = texture != null;
            if (texture != null)
                FitIconToSprite(relic.Icon);
        }

        private void RefreshLabel()
        {
            if (label == null)
                return;

            if (relic == null)
            {
                label.text = string.Empty;
                return;
            }

            string text = RelicText.Name(relic);
            if (_highlighted)
            {
                string detail = RelicText.Describe(relic);
                if (!string.IsNullOrEmpty(detail))
                    text += $"\n<size={detailSize}%><color=#C9CCD6>{detail}</color></size>";
            }

            if (price > 0)
            {
                bool afford = GameBootstrap.Currency != null && GameBootstrap.Currency.CanAfford(CurrencyType.RunGold, price);
                string priceHex = afford ? "FFDB59" : "FF594D";
                text += $"\n<size=68%><color=#{priceHex}>{price}</color></size>";
            }

            if (!string.IsNullOrEmpty(_prompt))
                text += $"\n<size=68%><color=#C9CCD6>{_prompt}</color></size>";
            label.text = text;
        }

        private void FitIconToSprite(Sprite sprite)
        {
            if (!icon.TryGetComponent(out MeshFilter filter))
                return;

            Rect r = sprite.textureRect;
            float w = sprite.texture.width;
            float h = sprite.texture.height;
            var uvCenter = new Vector2(r.center.x / w, r.center.y / h);
            var uvSize = new Vector2(r.width / w, r.height / h);

            var vertices = new Vector3[CircleSegments + 1];
            var uvs = new Vector2[CircleSegments + 1];
            var colors = new Color[CircleSegments + 1];
            var triangles = new int[CircleSegments * 3];

            vertices[0] = Vector3.zero;
            uvs[0] = uvCenter;
            colors[0] = Color.white;
            for (int i = 0; i < CircleSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / CircleSegments;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vertices[i + 1] = new Vector3(dir.x, dir.y, 0f) * 0.5f;
                uvs[i + 1] = uvCenter + Vector2.Scale(dir * iconCircle, uvSize);
                colors[i + 1] = Color.white;

                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % CircleSegments + 1;
                triangles[i * 3 + 2] = i + 1;
            }

            if (_disc == null)
                _disc = new Mesh { name = "RelicIconDisc" };
            _disc.Clear();
            _disc.vertices = vertices;
            _disc.uv = uvs;
            _disc.colors = colors;
            _disc.triangles = triangles;
            _disc.RecalculateBounds();
            filter.sharedMesh = _disc;
        }

        private void Tint(Renderer target, Color color)
        {
            if (target == null)
                return;

            _block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_block);
            _block.SetColor(TintId, color);
            target.SetPropertyBlock(_block);
        }

        private void LateUpdate()
        {
            float target = _highlighted ? highlightScale : 1f;
            _scale = Mathf.MoveTowards(_scale, target, Time.deltaTime * 2f);

            if (label != null)
            {
                bool show = _highlighted || price > 0;
                label.alpha = Mathf.MoveTowards(label.alpha, show ? 1f : 0f, Time.deltaTime * 6f);
            }

            Camera cam = Camera.main;

            if (billboard != null)
            {
                billboard.localPosition = _billboardRest + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
                float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * 0.03f;
                billboard.localScale = _billboardScale * (_scale * pulse);
                if (cam != null)
                    billboard.rotation = cam.transform.rotation;
            }

            if (label != null && cam != null)
                label.transform.rotation = cam.transform.rotation;
        }
    }
}
