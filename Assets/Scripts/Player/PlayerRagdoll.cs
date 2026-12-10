using System.Collections.Generic;
using UnityEngine;

namespace SlipUp
{
    public class PlayerRagdoll : MonoBehaviour
    {
        private static readonly string[] BoneTokens =
        {
            "hips", "spine", "chest", "neck", "head",
            "arm", "hand", "leg", "foot", "thigh", "calf", "shoulder",
            "pelvis", "forearm", "clavicle", "toe", "upleg", "bone",
        };

        [SerializeField] private Animator _animator;
        [SerializeField] private Rigidbody _body;
        [SerializeField] private CapsuleCollider _capsule;
        [SerializeField] private PlayerAnimator _playerAnimator;

        private readonly List<Rigidbody> _bones = new List<Rigidbody>();
        private readonly List<Collider> _boneColliders = new List<Collider>();
        private bool _isRagdoll;

        internal bool IsRagdoll => _isRagdoll;

        internal Transform FollowBone
        {
            get
            {
                for (int i = 0; i < _bones.Count; i++)
                {
                    string boneName = _bones[i].name.ToLowerInvariant();

                    if (boneName.Contains("hips") || boneName.Contains("hip") || boneName.Contains("pelvis"))
                    {
                        return _bones[i].transform;
                    }
                }

                return _bones[0].transform;
            }
        }

        private void Awake()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            if (_body == null)
            {
                _body = GetComponent<Rigidbody>();
            }

            if (_capsule == null)
            {
                _capsule = GetComponentInChildren<CapsuleCollider>();
            }

            if (_playerAnimator == null)
            {
                _playerAnimator = GetComponentInChildren<PlayerAnimator>();
            }

            BuildBones();
            SetRagdoll(false, Vector3.zero);
        }

        internal void Activate(Vector3 velocity)
        {
            if (_isRagdoll)
            {
                return;
            }

            SetRagdoll(true, velocity);
        }

        internal void RestoreStanding()
        {
            SetRagdoll(false, Vector3.zero);

            if (_animator == null)
            {
                return;
            }

            _animator.Rebind();
            _animator.Update(0f);
        }

        private void BuildBones()
        {
            if (_animator == null)
            {
                return;
            }

            Transform[] transforms = _animator.GetComponentsInChildren<Transform>();
            CollectBones(transforms, true);

            if (_bones.Count < 3)
            {
                CollectBones(transforms, false);
            }

            BindJoints();
        }

        private void CollectBones(Transform[] transforms, bool requireToken)
        {
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform bone = transforms[i];

                if (CanUseAsBone(bone, requireToken) == false)
                {
                    continue;
                }

                if (HasBone(bone))
                {
                    continue;
                }

                Rigidbody rigidbody = bone.GetComponent<Rigidbody>();

                if (rigidbody == null)
                {
                    rigidbody = bone.gameObject.AddComponent<Rigidbody>();
                }

                rigidbody.mass = 0.8f;
                rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
                rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                CapsuleCollider collider = bone.GetComponent<CapsuleCollider>();

                if (collider == null)
                {
                    collider = bone.gameObject.AddComponent<CapsuleCollider>();
                    collider.radius = 0.12f;
                    collider.height = 0.36f;
                    collider.direction = 1;
                }

                _bones.Add(rigidbody);
                _boneColliders.Add(collider);
            }
        }

        private bool HasBone(Transform bone)
        {
            for (int i = 0; i < _bones.Count; i++)
            {
                if (_bones[i].transform == bone)
                {
                    return true;
                }
            }

            return false;
        }

        private void BindJoints()
        {
            for (int i = 0; i < _bones.Count; i++)
            {
                Rigidbody bone = _bones[i];
                Rigidbody parentBody = FindParentBone(bone.transform);

                if (parentBody == null)
                {
                    continue;
                }

                CharacterJoint joint = bone.GetComponent<CharacterJoint>();

                if (joint == null)
                {
                    joint = bone.gameObject.AddComponent<CharacterJoint>();
                }

                joint.connectedBody = parentBody;
                joint.enableCollision = false;
                joint.enableProjection = true;
            }
        }

        private Rigidbody FindParentBone(Transform bone)
        {
            Transform parent = bone.parent;

            while (parent != null && parent != _animator.transform)
            {
                for (int i = 0; i < _bones.Count; i++)
                {
                    if (_bones[i].transform == parent)
                    {
                        return _bones[i];
                    }
                }

                parent = parent.parent;
            }

            return null;
        }

        private void SetRagdoll(bool isRagdoll, Vector3 velocity)
        {
            _isRagdoll = isRagdoll;

            if (_playerAnimator != null)
            {
                _playerAnimator.SetEnabled(isRagdoll == false);
            }

            if (_animator != null)
            {
                _animator.enabled = isRagdoll == false;
            }

            if (_capsule != null)
            {
                _capsule.enabled = isRagdoll == false;
            }

            if (_body != null)
            {
                if (isRagdoll)
                {
                    if (_body.isKinematic == false)
                    {
                        _body.linearVelocity = Vector3.zero;
                        _body.angularVelocity = Vector3.zero;
                    }

                    _body.isKinematic = true;
                    _body.detectCollisions = false;
                }
                else
                {
                    _body.detectCollisions = true;
                    _body.isKinematic = false;
                }
            }

            for (int i = 0; i < _bones.Count; i++)
            {
                Rigidbody bone = _bones[i];
                _boneColliders[i].enabled = isRagdoll;
                bone.detectCollisions = isRagdoll;
                bone.isKinematic = isRagdoll == false;

                if (isRagdoll == false)
                {
                    continue;
                }

                bone.linearVelocity = velocity;
                bone.angularVelocity = Vector3.zero;
            }
        }

        private bool CanUseAsBone(Transform transform, bool requireToken)
        {
            if (transform == _animator.transform)
            {
                return false;
            }

            if (transform.GetComponent<SkinnedMeshRenderer>() != null)
            {
                return false;
            }

            if (requireToken == false)
            {
                return transform.childCount > 0 || transform.parent != _animator.transform;
            }

            return IsBoneName(transform.name);
        }

        private static bool IsBoneName(string transformName)
        {
            string name = transformName.ToLowerInvariant();

            for (int i = 0; i < BoneTokens.Length; i++)
            {
                if (name.Contains(BoneTokens[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
