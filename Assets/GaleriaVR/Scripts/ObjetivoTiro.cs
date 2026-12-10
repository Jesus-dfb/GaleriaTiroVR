using UnityEngine;

namespace GaleriaVR
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ObjetivoTiro : MonoBehaviour
    {
        private Rigidbody cuerpo;
        private Vector3 posicionInicial;
        private Quaternion rotacionInicial;
        public bool Derribado { get; private set; }
        public event System.Action<ObjetivoTiro> AlDerribarse;
        public event System.Action<ObjetivoTiro> AlReiniciarse;

        private void Awake()
        {
            cuerpo = GetComponent<Rigidbody>();
            posicionInicial = transform.position;
            rotacionInicial = transform.rotation;
            // Estas dianas no necesitan interpolacion. Publicar la pose evita
            // depender de que una colision actualice su Transform visual.
            cuerpo.interpolation = RigidbodyInterpolation.None;
            cuerpo.position = posicionInicial;
            cuerpo.rotation = rotacionInicial;
            cuerpo.PublishTransform();
        }

        private void FixedUpdate()
        {
            if (Derribado)
                return;

            Vector3 verticalInicial = rotacionInicial * Vector3.up;
            Vector3 verticalActual = cuerpo.rotation * Vector3.up;
            bool estaInclinado = Vector3.Dot(verticalActual, verticalInicial) < 0.6f;
            bool haSalidoDelSoporte = Vector3.SqrMagnitude(cuerpo.position - posicionInicial) > 0.09f;
            if (estaInclinado || haSalidoDelSoporte)
            {
                Derribado = true;
                AlDerribarse?.Invoke(this);
                Debug.Log("Objetivo derribado: " + name, this);
            }
        }

        public void Reiniciar()
        {
            if (cuerpo == null)
                return;
            cuerpo.linearVelocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
            cuerpo.position = posicionInicial;
            cuerpo.rotation = rotacionInicial;
            // Mostrar la nueva pose inmediatamente, antes de otro paso fisico.
            cuerpo.PublishTransform();
            cuerpo.WakeUp();
            Derribado = false;
            AlReiniciarse?.Invoke(this);
        }
    }
}
