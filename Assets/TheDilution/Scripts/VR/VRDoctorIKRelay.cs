using UnityEngine;

namespace TheDilution.VR
{
    /// <summary>
    /// Attached directly alongside the Humanoid Animator on the AI Doctor character so Unity invokes
    /// OnAnimatorIK every frame for natural head/eye look-at tracking and subtle presentation gestures.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class VRDoctorIKRelay : MonoBehaviour
    {
        public Vector3 targetLookPosition;
        public float targetLookWeight = 0.85f;
        public Vector3 targetRightHandPoint;
        public float targetGestureWeight = 0f;

        private Animator _animator;
        private Vector3 _smoothLookPos;
        private float _smoothLookWeight;
        private float _smoothGestureWeight;
        private bool _initialized;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null || !_animator.isHuman)
                return;

            if (!_initialized)
            {
                _smoothLookPos = targetLookPosition != Vector3.zero
                    ? targetLookPosition
                    : transform.position + transform.forward * 2.0f + Vector3.up * 1.55f;
                _initialized = true;
            }

            float dt = Time.deltaTime;
            float smooth = 1f - Mathf.Exp(-5.5f * dt);

            _smoothLookPos = Vector3.Lerp(_smoothLookPos, targetLookPosition, smooth);
            _smoothLookWeight = Mathf.Lerp(_smoothLookWeight, Mathf.Clamp01(targetLookWeight), smooth);
            _smoothGestureWeight = Mathf.Lerp(_smoothGestureWeight, Mathf.Clamp01(targetGestureWeight), 1f - Mathf.Exp(-4.0f * dt));

            if (_smoothLookWeight > 0.01f)
            {
                _animator.SetLookAtWeight(_smoothLookWeight, 0.20f, 0.78f, 0.92f, 0.55f);
                _animator.SetLookAtPosition(_smoothLookPos);
            }

            if (_smoothGestureWeight > 0.01f && targetRightHandPoint != Vector3.zero)
            {
                // Compute a natural shoulder-height presentation gesture pointing loosely toward the target station
                Vector3 shoulder = transform.position + Vector3.up * 1.38f + transform.right * 0.20f;
                Vector3 dir = (targetRightHandPoint - shoulder).normalized;
                Vector3 handGoal = shoulder + dir * 0.44f + Vector3.down * 0.06f;

                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, _smoothGestureWeight * 0.52f);
                _animator.SetIKPosition(AvatarIKGoal.RightHand, handGoal);
            }
            else
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            }
        }
    }
}
