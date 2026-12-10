using UnityEngine;
using UnityEngine.Rendering;

namespace GaleriaVR
{
    public sealed class MiraArmaVR : MonoBehaviour
    {
        private readonly RaycastHit[] impactos = new RaycastHit[32];
        private static readonly Color ColorLibre = new Color(0.05f, 0.95f, 0.9f);
        private static readonly Color ColorObjetivo = new Color(0.15f, 1f, 0.12f);
        private Transform boca;
        private Material materialPropio;
        private LineRenderer laser;
        private LineRenderer cruzHorizontal;
        private LineRenderer cruzVertical;
        private float umbralActivacion;
        private float distanciaMaxima;
        private bool activa;
        private bool sobreObjetivo;

        public void Configurar(Transform bocaCanon, Material materialBase, float umbral, float alcance)
        {
            boca = bocaCanon;
            umbralActivacion = Mathf.Clamp(umbral, 0.01f, 0.45f);
            distanciaMaxima = Mathf.Max(0.1f, alcance);
            if (laser != null)
                return;
            if (boca == null || materialBase == null)
            {
                Debug.LogError("La mira necesita BocaCanon y el material de la estela de BalaVR.", this);
                return;
            }

            // Es una copia: cambiar la mira no cambia el material de las balas.
            materialPropio = new Material(materialBase) { name = "Material de mira VR" };
            materialPropio.SetColor("_BaseColor", ColorLibre);
            Transform soporte = new GameObject("Mira laser").transform;
            soporte.SetParent(transform, false);
            laser = CrearLinea(soporte, "Rayo", 0.002f);
            cruzHorizontal = CrearLinea(soporte, "Cruz horizontal", 0.003f);
            cruzVertical = CrearLinea(soporte, "Cruz vertical", 0.003f);
        }

        public void ActualizarPresion(float presion)
        {
            if (!isActiveAndEnabled || laser == null)
                return;
            // Dos umbrales evitan parpadeos si el dedo oscila cerca de la activacion.
            if (activa)
                activa = presion > umbralActivacion * 0.65f;
            else
                activa = presion >= umbralActivacion;
            if (!activa)
                Ocultar();
        }

        private void LateUpdate()
        {
            if (!activa || boca == null || laser == null)
                return;

            Vector3 origen = boca.position;
            Vector3 direccion = boca.forward;
            int cantidad = Physics.RaycastNonAlloc(origen, direccion, impactos, distanciaMaxima,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float distanciaCercana = distanciaMaxima;
            RaycastHit cercano = default;
            bool hayImpacto = false;
            for (int i = 0; i < cantidad; i++)
            {
                Collider objeto = impactos[i].collider;
                // La mira no se detiene sobre el arma ni sobre las balas en vuelo.
                if (objeto == null || objeto.transform.IsChildOf(transform)
                    || objeto.GetComponentInParent<ProyectilVR>() != null
                    || impactos[i].distance >= distanciaCercana)
                    continue;
                cercano = impactos[i];
                distanciaCercana = cercano.distance;
                hayImpacto = true;
            }

            ObjetivoTiro objetivo = hayImpacto ? cercano.collider.GetComponentInParent<ObjetivoTiro>() : null;
            bool nuevoObjetivo = objetivo != null && !objetivo.Derribado;
            if (nuevoObjetivo != sobreObjetivo)
            {
                sobreObjetivo = nuevoObjetivo;
                materialPropio.SetColor("_BaseColor", sobreObjetivo ? ColorObjetivo : ColorLibre);
            }

            laser.enabled = true;
            laser.SetPosition(0, origen);
            laser.SetPosition(1, hayImpacto ? cercano.point : origen + direccion * distanciaMaxima);
            cruzHorizontal.enabled = cruzVertical.enabled = hayImpacto;
            if (!hayImpacto)
                return;

            // La cruz queda sobre la superficie alcanzada, con un pequeno margen
            // para que la profundidad de la propia lata no la tape.
            Vector3 centro = cercano.point + cercano.normal * 0.006f;
            Vector3 derecha = Vector3.Cross(cercano.normal, boca.up);
            if (derecha.sqrMagnitude < 0.001f)
                derecha = Vector3.Cross(cercano.normal,
                    Mathf.Abs(cercano.normal.y) < 0.99f ? Vector3.up : Vector3.forward);
            derecha.Normalize();
            Vector3 arriba = Vector3.Cross(derecha, cercano.normal).normalized;
            const float mitadCruz = 0.0175f;
            cruzHorizontal.SetPosition(0, centro - derecha * mitadCruz);
            cruzHorizontal.SetPosition(1, centro + derecha * mitadCruz);
            cruzVertical.SetPosition(0, centro - arriba * mitadCruz);
            cruzVertical.SetPosition(1, centro + arriba * mitadCruz);
        }

        private LineRenderer CrearLinea(Transform padre, string nombre, float ancho)
        {
            GameObject objeto = new GameObject(nombre);
            objeto.transform.SetParent(padre, false);
            LineRenderer linea = objeto.AddComponent<LineRenderer>();
            linea.sharedMaterial = materialPropio;
            linea.useWorldSpace = true;
            linea.positionCount = 2;
            linea.startWidth = linea.endWidth = ancho;
            linea.numCapVertices = 2;
            linea.shadowCastingMode = ShadowCastingMode.Off;
            linea.receiveShadows = false;
            linea.lightProbeUsage = LightProbeUsage.Off;
            linea.reflectionProbeUsage = ReflectionProbeUsage.Off;
            linea.enabled = false;
            return linea;
        }

        public void Ocultar()
        {
            activa = false;
            if (laser != null)
                laser.enabled = false;
            if (cruzHorizontal != null)
                cruzHorizontal.enabled = false;
            if (cruzVertical != null)
                cruzVertical.enabled = false;
        }

        private void OnDisable()
        {
            Ocultar();
        }

        private void OnDestroy()
        {
            if (materialPropio != null)
                Destroy(materialPropio);
        }
    }
}
