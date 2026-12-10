using System.Collections.Generic;
using UnityEngine;

namespace SlipUp
{
    public class RunnerSpawner : MonoBehaviour
    {
        [SerializeField] private Runner _template;

        private readonly List<Runner> _extras = new List<Runner>();
        private Runner _runner;

        private void Awake()
        {
            _template.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            _extras.Clear();
            _runner = null;
            _template = null;
        }

        internal Runner Spawn(Vector3 position, Quaternion rotation)
        {
            Despawn();
            _runner = Instantiate(_template, position, rotation, transform);
            return _runner;
        }

        internal Runner SpawnExtra(Vector3 position, Quaternion rotation)
        {
            Runner runner = Instantiate(_template, position, rotation, transform);
            runner.gameObject.SetActive(true);
            _extras.Add(runner);
            return runner;
        }

        internal void Despawn()
        {
            DespawnExtras();

            if (_runner == null)
            {
                return;
            }

            Runner runner = _runner;
            _runner = null;
            runner.gameObject.SetActive(false);
            Destroy(runner.gameObject);
        }

        internal void DespawnExtras()
        {
            for (int i = 0; i < _extras.Count; i++)
            {
                Runner extra = _extras[i];

                if (extra == null)
                {
                    continue;
                }

                extra.gameObject.SetActive(false);
                Destroy(extra.gameObject);
            }

            _extras.Clear();
        }
    }
}
