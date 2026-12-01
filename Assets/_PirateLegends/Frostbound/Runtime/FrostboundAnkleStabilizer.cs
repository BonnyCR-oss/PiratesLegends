using UnityEngine;

namespace PirateLegends.Frostbound
{
    /// <summary>
    /// Runs after Animator evaluation in LateUpdate to keep Frostbound's ankles & boots 100% straight and level:
    /// 1. Removes lateral animation roll/twist via swing-twist decomposition around local X.
    /// 2. Straightens the bind-pose outward splay so both boots point cleanly forward along transform.forward.
    /// 3. Levels any outward/inward ankle tilt so the boot soles stay flat without bending outward.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class FrostboundAnkleStabilizer : MonoBehaviour
    {
        [SerializeField] private float minAnklePitch = -18f;
        [SerializeField] private float maxAnklePitch = 22f;
        [SerializeField] private float minToePitch   = -8f;
        [SerializeField] private float maxToePitch   = 10f;
        [SerializeField, Range(0f, 1f)] private float straightenYawStrength  = 0.92f;
        [SerializeField, Range(0f, 1f)] private float levelAnkleRollStrength = 0.95f;

        private Animator animator;
        private Transform leftFoot, rightFoot, leftToe, rightToe;
        private Quaternion leftFootBind, rightFootBind, leftToeBind, rightToeBind;
        private bool initialized;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (initialized) return;
            animator = GetComponentInChildren<Animator>();
            if (!animator || !animator.isHuman) return;

            leftFoot  = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            leftToe   = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            rightToe  = animator.GetBoneTransform(HumanBodyBones.RightToes);

            var smr = GetComponentInChildren<SkinnedMeshRenderer>();
            leftFootBind  = GetBindLocalRotation(smr, leftFoot,  new Quaternion(0.384300f,  0.075402f, -0.031511f, 0.919584f));
            rightFootBind = GetBindLocalRotation(smr, rightFoot, new Quaternion(0.398699f, -0.072470f,  0.031624f, 0.913667f));
            leftToeBind   = GetBindLocalRotation(smr, leftToe,   new Quaternion(0.388871f,  0.139591f, -0.059737f, 0.908694f));
            rightToeBind  = GetBindLocalRotation(smr, rightToe,  new Quaternion(0.370095f, -0.122244f,  0.049198f, 0.919601f));

            initialized = true;
        }

        private static Quaternion GetBindLocalRotation(SkinnedMeshRenderer smr, Transform bone, Quaternion fallback)
        {
            if (!smr || !smr.sharedMesh || !bone || !bone.parent) return fallback;
            var bones = smr.bones;
            var binds = smr.sharedMesh.bindposes;
            if (bones == null || binds == null || bones.Length != binds.Length) return fallback;

            int boneIdx = -1, parentIdx = -1;
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == bone) boneIdx = i;
                else if (bones[i] == bone.parent) parentIdx = i;
            }
            if (boneIdx < 0 || parentIdx < 0) return fallback;

            Matrix4x4 localBind = binds[parentIdx] * binds[boneIdx].inverse;
            return localBind.rotation;
        }

        private void LateUpdate()
        {
            if (!initialized) Initialize();
            if (!initialized) return;

            StabilizeFootAndToe(leftFoot,  leftFootBind,  leftToe,  leftToeBind);
            StabilizeFootAndToe(rightFoot, rightFootBind, rightToe, rightToeBind);
        }

        private void StabilizeFootAndToe(Transform foot, Quaternion footBind, Transform toe, Quaternion toeBind)
        {
            if (!foot) return;

            // 1. Keep pure forward/backward ankle flex (local X) relative to clean bind pose
            float footPitch = ExtractClampedPitchX(foot, footBind, minAnklePitch, maxAnklePitch);
            foot.localRotation = footBind * Quaternion.AngleAxis(footPitch, Vector3.right);

            Vector3 charFwd = transform.forward;
            charFwd.y = 0f;
            if (charFwd.sqrMagnitude > 0.001f)
            {
                charFwd.Normalize();
                Vector3 charRight = Vector3.Cross(Vector3.up, charFwd).normalized;

                // 2. Straighten outward yaw splay so the boot points forward along charFwd
                if (toe && straightenYawStrength > 0.01f)
                {
                    Vector3 footDir = toe.position - foot.position;
                    footDir.y = 0f;
                    if (footDir.sqrMagnitude > 0.0004f)
                    {
                        float yawErr = Vector3.SignedAngle(charFwd, footDir.normalized, Vector3.up);
                        yawErr = Mathf.Clamp(yawErr, -40f, 40f);
                        foot.rotation = Quaternion.AngleAxis(-yawErr * straightenYawStrength, Vector3.up) * foot.rotation;
                    }
                }

                // 3. Level outward/inward ankle roll so the boot sole stays flat (never bends outward!)
                if (levelAnkleRollStrength > 0.01f)
                {
                    Vector3 curRight = Vector3.ProjectOnPlane(foot.right, charFwd);
                    if (curRight.sqrMagnitude > 0.001f)
                    {
                        curRight.Normalize();
                        Vector3 desiredRight = Vector3.Dot(curRight, charRight) >= 0f ? charRight : -charRight;
                        float rollErr = Vector3.SignedAngle(curRight, desiredRight, charFwd);
                        rollErr = Mathf.Clamp(rollErr, -45f, 45f);
                        foot.rotation = Quaternion.AngleAxis(rollErr * levelAnkleRollStrength, charFwd) * foot.rotation;
                    }
                }
            }

            // 4. Keep toe aligned cleanly with the straightened boot
            if (toe)
            {
                float toePitch = ExtractClampedPitchX(toe, toeBind, minToePitch, maxToePitch);
                toe.localRotation = toeBind * Quaternion.AngleAxis(toePitch, Vector3.right);
            }
        }

        private static float ExtractClampedPitchX(Transform bone, Quaternion bindLocalRot, float minPitch, float maxPitch)
        {
            Quaternion delta = Quaternion.Inverse(bindLocalRot) * bone.localRotation;
            Quaternion twistX = new Quaternion(delta.x, 0f, 0f, delta.w);
            float mag = Mathf.Sqrt(twistX.x * twistX.x + twistX.w * twistX.w);
            float pitchDeg = 0f;
            if (mag > 0.0001f)
            {
                twistX.x /= mag;
                twistX.w /= mag;
                if (twistX.w < 0f) { twistX.x = -twistX.x; twistX.w = -twistX.w; }
                pitchDeg = 2f * Mathf.Atan2(twistX.x, twistX.w) * Mathf.Rad2Deg;
            }
            return Mathf.Clamp(pitchDeg, minPitch, maxPitch);
        }
    }
}
