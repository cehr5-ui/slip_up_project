using UnityEngine;

namespace SlipUp
{
    public class DisappearingPlatform : MonoBehaviour
    {
        private enum Phase
        {
            None = 0,
            Idle = 1,
            FadingOut = 2,
            Hidden = 3,
            FadingIn = 4,
        }

        [SerializeField] private MeshRenderer _renderer;
        [SerializeField] private Collider _collider;
        [SerializeField] private float _fadeOutDuration = 1.1f;
        [SerializeField] private float _hiddenDuration = 2f;
        [SerializeField] private float _fadeInDuration = 0.7f;

        private Material _material;
        private Color _opaqueColor;
        private Phase _phase;
        private float _elapsed;

        internal void Bind(MeshRenderer meshRenderer, Collider platformCollider)
        {
            _renderer = meshRenderer;
            _collider = platformCollider;
        }

        private void Awake()
        {
            _material = _renderer.material;
            _opaqueColor = ReadColor(_material);
            ConfigureTransparent(_material);
            ApplyAlpha(1f);
        }

        private void OnEnable()
        {
            RestoreVisible();
        }

        private void OnDisable()
        {
            RestoreVisible();
        }

        private void OnDestroy()
        {
            if (_material != null)
            {
                Destroy(_material);
                _material = null;
            }

            _renderer = null;
            _collider = null;
        }

        private void Update()
        {
            if (_phase == Phase.Idle || _phase == Phase.None)
            {
                return;
            }

            _elapsed += Time.deltaTime;

            if (_phase == Phase.FadingOut)
            {
                float duration = Mathf.Max(_fadeOutDuration, 0.01f);
                float alpha = 1f - Mathf.Clamp01(_elapsed / duration);
                ApplyAlpha(alpha);

                if (_elapsed < duration)
                {
                    return;
                }

                BeginHidden();
                return;
            }

            if (_phase == Phase.Hidden)
            {
                if (_elapsed < _hiddenDuration)
                {
                    return;
                }

                BeginFadeIn();
                return;
            }

            float fadeInDuration = Mathf.Max(_fadeInDuration, 0.01f);
            ApplyAlpha(Mathf.Clamp01(_elapsed / fadeInDuration));

            if (_elapsed < fadeInDuration)
            {
                return;
            }

            RestoreVisible();
        }

        private void RestoreVisible()
        {
            _phase = Phase.Idle;
            _elapsed = 0f;
            ApplyAlpha(1f);
            _collider.enabled = true;
        }

        private void BeginHidden()
        {
            _phase = Phase.Hidden;
            _elapsed = 0f;
            ApplyAlpha(0f);
            _collider.enabled = false;
        }

        private void BeginFadeIn()
        {
            _phase = Phase.FadingIn;
            _elapsed = 0f;
            _collider.enabled = true;
            ApplyAlpha(0f);
        }

        private void ApplyAlpha(float alpha)
        {
            if (_material == null)
            {
                return;
            }

            Color color = _opaqueColor;
            color.a = alpha;
            WriteColor(_material, color);
        }

        private static Color ReadColor(Material material)
        {
            if (material.HasProperty("_BaseColor"))
            {
                return material.GetColor("_BaseColor");
            }

            return material.color;
        }

        private static void WriteColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            material.color = color;
        }

        private static void ConfigureTransparent(Material material)
        {
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
            }

            if (material.HasProperty("_Blend"))
            {
                material.SetFloat("_Blend", 0f);
            }

            if (material.HasProperty("_SrcBlend"))
            {
                material.SetFloat("_SrcBlend", 5f);
            }

            if (material.HasProperty("_DstBlend"))
            {
                material.SetFloat("_DstBlend", 10f);
            }

            if (material.HasProperty("_ZWrite"))
            {
                material.SetFloat("_ZWrite", 0f);
            }

            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = 3000;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_phase != Phase.Idle)
            {
                return;
            }

            Rigidbody body = collision.rigidbody;

            if (body == null)
            {
                return;
            }

            if (body.TryGetComponent(out Runner _) == false)
            {
                return;
            }

            _phase = Phase.FadingOut;
            _elapsed = 0f;
        }
    }
}

