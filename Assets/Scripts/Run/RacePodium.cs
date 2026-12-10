using UnityEngine;

namespace SlipUp
{
    internal sealed class RacePodium
    {
        private const float FirstHeight = 1.2f;
        private const float SecondHeight = 0.7f;
        private const float ThirdHeight = 0.4f;
        private const float PadScale = 1.4f;

        private GameObject _root;
        private Transform _focus;
        private Material _gold;
        private Material _silver;
        private Material _bronze;
        private Material _floor;

        internal Transform Focus => _focus;

        internal void Build(Transform parent, Vector3 origin, Quaternion rotation)
        {
            Dispose();
            _gold = CreateMaterial(UiStyle.Gold);
            _silver = CreateMaterial(UiStyle.Silver);
            _bronze = CreateMaterial(UiStyle.Bronze);
            _floor = CreateMaterial(new Color(0.22f, 0.26f, 0.32f, 1f));
            _root = new GameObject("RacePodium");
            _root.transform.SetParent(parent, false);
            _root.transform.SetPositionAndRotation(origin, rotation);
            _root.transform.localScale = Vector3.one;
            CreateStep("First", new Vector3(0f, FirstHeight * 0.5f, 0f), new Vector3(1.8f, FirstHeight, 1.8f), _gold);
            CreateStep("Second", new Vector3(-1.8f, SecondHeight * 0.5f, 0.15f), new Vector3(1.6f, SecondHeight, 1.6f), _silver);
            CreateStep("Third", new Vector3(1.8f, ThirdHeight * 0.5f, 0.15f), new Vector3(1.6f, ThirdHeight, 1.6f), _bronze);
            CreateStep("Pad", new Vector3(0f, 0.05f, 1.6f), new Vector3(6.4f * PadScale, 0.1f, 3.4f * PadScale), _floor);
            GameObject focusObject = new GameObject("PodiumFocus");
            _focus = focusObject.transform;
            _focus.SetParent(_root.transform, false);
            _focus.localPosition = new Vector3(0f, 1.55f, 0f);
            _focus.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
        }

        internal void Place(Runner runner, int place)
        {
            Vector3 local = PlaceLocal(place);
            Quaternion facing = _root.transform.rotation;
            Vector3 world = _root.transform.TransformPoint(local);
            runner.StandAt(world, facing);
        }

        internal void Dispose()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
            }

            _root = null;
            _focus = null;
            DestroyMaterial(_gold);
            DestroyMaterial(_silver);
            DestroyMaterial(_bronze);
            DestroyMaterial(_floor);
            _gold = null;
            _silver = null;
            _bronze = null;
            _floor = null;
        }

        private static Vector3 PlaceLocal(int place)
        {
            if (place == 1)
            {
                return new Vector3(0f, FirstHeight, 0f);
            }

            if (place == 2)
            {
                return new Vector3(-1.8f, SecondHeight, 0.15f);
            }

            if (place == 3)
            {
                return new Vector3(1.8f, ThirdHeight, 0.15f);
            }

            return new Vector3(3.4f, 0.1f, 0.4f);
        }

        private void CreateStep(string name, Vector3 localPosition, Vector3 size, Material material)
        {
            GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.name = name;
            step.transform.SetParent(_root.transform, false);
            step.transform.localPosition = localPosition;
            step.transform.localRotation = Quaternion.identity;
            step.transform.localScale = size;
            MeshRenderer renderer = step.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            Collider collider = step.GetComponent<Collider>();
            collider.enabled = false;
        }

        private static Material CreateMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            Material material = new Material(shader);
            material.color = color;

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            return material;
        }

        private static void DestroyMaterial(Material material)
        {
            if (material == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(material);
                return;
            }

            Object.DestroyImmediate(material);
        }
    }
}
