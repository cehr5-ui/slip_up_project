using System;
using UnityEngine;

namespace SlipUp
{
    [DefaultExecutionOrder(-20)]
    public class CharacterSkin : MonoBehaviour
    {
        private static readonly Color[] SkinColors =
        {
            new Color(1f, 0.15f, 0.12f, 1f),
            new Color(0.2f, 0.55f, 1f, 1f),
            new Color(0.2f, 0.85f, 0.4f, 1f),
            new Color(1f, 0.82f, 0.2f, 1f),
        };

        private static readonly string[] SkinNames =
        {
            "Красный",
            "Синий",
            "Зелёный",
            "Жёлтый",
        };

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static int SelectedIndex;

        internal static event Action PaletteChanged;

        internal static int SelectedPalette => SelectedIndex;

        internal static Color SelectedColor => SkinColors[WrapIndex(SelectedIndex)];

        internal static string SelectedName => SkinNames[WrapIndex(SelectedIndex)];

        [SerializeField] private SkinnedMeshRenderer _renderer;
        [SerializeField] private PlayerCollector _collector;

        private Material[] _shared;
        private Material[] _skins;
        private bool _isReady;
        private bool _isPaletteLocked;
        private int _lockedIndex;

        internal SkinnedMeshRenderer Renderer => _renderer;

        private void Awake()
        {
            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<SkinnedMeshRenderer>();
            }

            if (_collector == null)
            {
                _collector = GetComponent<PlayerCollector>();
            }

            BuildSkins();
            ApplySelected();
            _isReady = true;
        }

        private void OnDestroy()
        {
            DestroySkins();
            _renderer = null;
            _collector = null;
        }

        internal static void Cycle()
        {
            SelectedIndex++;

            if (SelectedIndex >= SkinColors.Length)
            {
                SelectedIndex = 0;
            }

            CharacterSkin[] skins = FindObjectsByType<CharacterSkin>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int i = 0; i < skins.Length; i++)
            {
                if (skins[i]._isPaletteLocked)
                {
                    continue;
                }

                skins[i].ApplySelected();
            }

            PaletteChanged?.Invoke();
        }

        internal static Color GetPaletteColor(int index)
        {
            return SkinColors[WrapIndex(index)];
        }

        internal static string GetPaletteName(int index)
        {
            return SkinNames[WrapIndex(index)];
        }

        internal void LockPalette(int index)
        {
            _isPaletteLocked = true;
            _lockedIndex = index;
            ApplyIndex(index);
        }

        private void BuildSkins()
        {
            _shared = _renderer.sharedMaterials;
            _skins = new Material[SkinColors.Length];

            Material source = _shared[0];

            for (int i = 0; i < SkinColors.Length; i++)
            {
                Material skin = new Material(source);
                SetColor(skin, SkinColors[i]);
                _skins[i] = skin;
            }
        }

        private void ApplySelected()
        {
            if (_isPaletteLocked)
            {
                ApplyIndex(_lockedIndex);
                return;
            }

            ApplyIndex(SelectedIndex);
        }

        private static int WrapIndex(int index)
        {
            int count = SkinColors.Length;

            if (index < 0)
            {
                index = 0;
            }

            return index % count;
        }

        private void ApplyIndex(int index)
        {
            if (_skins == null)
            {
                return;
            }

            index = WrapIndex(index);

            Material[] materials = new Material[_shared.Length];

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = _skins[index];
            }

            _renderer.sharedMaterials = materials;

            if (_isReady && _collector != null)
            {
                _collector.RefreshColors();
            }
        }

        private void DestroySkins()
        {
            if (_skins == null)
            {
                return;
            }

            for (int i = 0; i < _skins.Length; i++)
            {
                Destroy(_skins[i]);
                _skins[i] = null;
            }

            _skins = null;
            _shared = null;
        }

        private static void SetColor(Material material, Color color)
        {
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, color);
            }

            material.color = color;
        }
    }
}
