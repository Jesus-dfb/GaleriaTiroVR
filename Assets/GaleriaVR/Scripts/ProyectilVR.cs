using UnityEngine;

namespace GaleriaVR
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class ProyectilVR : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float tiempoDeVida = 3f;
        [SerializeField, Min(0f)] private float impulsoImpacto = 0.8f;
        private Vector3 direccion;
        private bool haImpactado;

        public void Lanzar(Vector3 velocidad)
        {
            Rigidbody cuerpo = GetComponent<Rigidbody>();
            cuerpo.useGravity = false;
            cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            cuerpo.linearVelocity = velocidad;
            direccion = velocidad.normalized;
            Destroy(gameObject, tiempoDeVida);
        }

        private void OnCollisionEnter(Collision colision)
        {
            if (haImpactado)
                return;
            haImpactado = true;

            // Un impulso extra hace legible el impacto incluso en latas pequenas.
            Rigidbody objetivo = colision.rigidbody;
            if (objetivo != null && !objetivo.isKinematic && colision.contactCount > 0)
                objetivo.AddForceAtPosition(direccion * impulsoImpacto,
                    colision.GetContact(0).point, ForceMode.Impulse);

            // Dejar que la estela se desvanezca tras destruir la bala.
            TrailRenderer estela = GetComponentInChildren<TrailRenderer>();
            if (estela != null)
            {
                estela.emitting = false;
                estela.transform.SetParent(null, true);
                Destroy(estela.gameObject, estela.time);
            }
            Destroy(gameObject);
        }
    }
}
