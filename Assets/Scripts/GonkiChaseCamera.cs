using UnityEngine;

namespace Gonki
{
    public sealed class GonkiChaseCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 4.2f, -8.5f);
        [SerializeField] private float followSharpness = 5f;
        [SerializeField] private float lookHeight = 1.1f;

        public void SetTarget(Transform value) => target = value;

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = target.TransformPoint(offset);
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, blend);
            Vector3 lookPoint = target.position + Vector3.up * lookHeight + target.forward * 3f;
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(lookPoint - transform.position, Vector3.up), blend);
        }
    }
}
