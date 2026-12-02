using UnityEngine;

namespace StatuaNagrod.Demo
{
    // Kamera sceny demo (3D): trzyma się za graczem z góry i z tyłu. Obrót kamery ustawiasz w scenie, tu zmienia się tylko położenie.
    public sealed class DemoCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 9f, -8f);
        [SerializeField, Min(0f)] private float smoothing = 8f;

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 wanted = target.position + offset;
            float blend = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, wanted, blend);
        }
    }
}
