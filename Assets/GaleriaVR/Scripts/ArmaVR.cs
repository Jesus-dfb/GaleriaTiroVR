using System.Collections;
using UnityEngine;

namespace GaleriaVR
{
    public sealed class ArmaVR : MonoBehaviour
    {
        [Header("Disparo")]
        [SerializeField] private Transform bocaCanon;
        [SerializeField] private ProyectilVR prefabBala;
        [SerializeField, Min(1f)] private float velocidadBala = 30f;
        [SerializeField, Min(0.05f)] private float intervaloDisparo = 0.18f;
        [Header("Sonido del disparo")]
        [SerializeField] private AudioClip[] sonidosDisparo = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float volumenDisparo = 0.5f;
        [Header("Mira y recorrido del gatillo derecho")]
        [SerializeField, Range(0.01f, 0.45f)] private float umbralMira = 0.12f;
        [SerializeField, Range(0.5f, 1f)] private float umbralDisparo = 0.85f;
        [SerializeField, Min(0.1f)] private float alcanceMira = 20f;
        [Header("Vibracion del mando derecho")]
        [SerializeField, Range(0f, 1f)] private float intensidadVibracion = 0.45f;
        [SerializeField, Range(0f, 1f)] private float frecuenciaVibracion = 1f;
        [SerializeField, Min(0f)] private float duracionVibracion = 0.07f;
        [Header("Linterna del arma: boton A")]
        [SerializeField] private Light luzLinterna;
        [SerializeField, Min(0f)] private float intensidadLinterna = 12f;
        [SerializeField, Min(0.1f)] private float alcanceLinterna = 12f;
        [SerializeField, Range(1f, 179f)] private float anguloLinterna = 38f;
        [SerializeField] private Color colorLinterna = new Color(1f, 0.96f, 0.86f);
        [Header("Objetivos de prueba: boton B para recolocarlos")]
        [SerializeField] private ObjetivoTiro[] objetivosDePrueba;
        [SerializeField] private GestorPuntuacion gestorPuntuacion;

        private float siguienteDisparo;
        private Coroutine rutinaVibracion;
        private bool vibracionActiva;
        private bool gatilloDisparado;
        private MiraArmaVR mira;
        private AudioSource fuenteDisparo;

        private void Awake()
        {
            PrepararSonido();
            PrepararLinterna();
            PrepararMira();
        }

        private void PrepararSonido()
        {
            Transform anclaje = bocaCanon != null ? bocaCanon : transform;
            fuenteDisparo = anclaje.GetComponent<AudioSource>();
            if (fuenteDisparo == null)
                fuenteDisparo = anclaje.gameObject.AddComponent<AudioSource>();
            fuenteDisparo.playOnAwake = false;
            fuenteDisparo.loop = false;
            fuenteDisparo.spatialBlend = 1f;
            fuenteDisparo.dopplerLevel = 0f;
            fuenteDisparo.rolloffMode = AudioRolloffMode.Logarithmic;
            fuenteDisparo.minDistance = 1f;
            fuenteDisparo.maxDistance = 30f;
        }

        private void ReproducirDisparo()
        {
            if (fuenteDisparo == null || sonidosDisparo == null || sonidosDisparo.Length == 0)
                return;
            AudioClip sonido = sonidosDisparo[Random.Range(0, sonidosDisparo.Length)];
            if (sonido != null)
                // PlayOneShot permite que los disparos rapidos se solapen sin cortarse.
                fuenteDisparo.PlayOneShot(sonido, volumenDisparo);
        }

        private void PrepararMira()
        {
            if (bocaCanon == null)
                return;
            mira = GetComponent<MiraArmaVR>();
            if (mira == null)
                mira = gameObject.AddComponent<MiraArmaVR>();
            TrailRenderer estela = prefabBala != null
                ? prefabBala.GetComponentInChildren<TrailRenderer>(true) : null;
            // Reutilizar una referencia incluida en el prefab garantiza que el shader
            // de la mira tambien se incluya en la build de Android.
            mira.Configurar(bocaCanon, estela != null ? estela.sharedMaterial : null,
                umbralMira, alcanceMira);
        }

        private void PrepararLinterna()
        {
            if (luzLinterna == null)
            {
                // Se crea al arrancar: tambien se aplica al arma que ya hay en la escena.
                Transform anclaje = bocaCanon != null ? bocaCanon : transform;
                Transform soporte = anclaje.Find("Linterna");
                if (soporte == null)
                {
                    soporte = new GameObject("Linterna").transform;
                    soporte.SetParent(anclaje, false);
                    soporte.localPosition = new Vector3(0f, -0.04f, 0f);
                    soporte.localRotation = Quaternion.identity;
                }
                luzLinterna = soporte.GetComponent<Light>();
                if (luzLinterna == null)
                    luzLinterna = soporte.gameObject.AddComponent<Light>();
            }

            luzLinterna.type = LightType.Spot;
            luzLinterna.color = colorLinterna;
            luzLinterna.intensity = Mathf.Max(0f, intensidadLinterna);
            luzLinterna.range = Mathf.Max(0.1f, alcanceLinterna);
            luzLinterna.spotAngle = Mathf.Clamp(anguloLinterna, 1f, 179f);
            luzLinterna.innerSpotAngle = luzLinterna.spotAngle * 0.65f;
            // Una sola luz sin sombras mantiene bajo el coste de la linterna en Quest.
            luzLinterna.shadows = LightShadows.None;
            luzLinterna.enabled = false;
        }

        private void Update()
        {
            // Axis1D permite distinguir apuntar suavemente de completar el disparo.
            float presionGatillo = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
            if (mira != null)
                mira.ActualizarPresion(presionGatillo);
            if (presionGatillo <= 0.25f)
                gatilloDisparado = false;
            if (!gatilloDisparado && presionGatillo >= umbralDisparo)
            {
                gatilloDisparado = true;
                Disparar();
            }

            // One en RTouch corresponde al boton A; GetDown alterna una sola vez por pulsacion.
            if (OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch))
                AlternarLinterna();

            if (OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch))
                ReiniciarObjetivos();
        }

        [ContextMenu("Alternar linterna (durante Play)")]
        public void AlternarLinterna()
        {
            if (Application.isPlaying && luzLinterna != null)
                luzLinterna.enabled = !luzLinterna.enabled;
        }

        [ContextMenu("Disparar (durante Play)")]
        public void Disparar()
        {
            if (!Application.isPlaying || Time.time < siguienteDisparo)
                return;

            if (bocaCanon == null || prefabBala == null)
            {
                Debug.LogError("ArmaVR: faltan Boca Canon o Prefab Bala en el Inspector.", this);
                return;
            }

            siguienteDisparo = Time.time + intervaloDisparo;
            // La bala nace en el mundo: no queda como hija del mando.
            ProyectilVR bala = Instantiate(prefabBala, bocaCanon.position, bocaCanon.rotation);
            bala.Lanzar(bocaCanon.forward * velocidadBala);
            ReproducirDisparo();
            IniciarVibracion();
        }

        private void IniciarVibracion()
        {
            // Cancelar el pulso anterior evita que su corrutina corte un disparo nuevo.
            DetenerVibracion();
            if (intensidadVibracion <= 0f || duracionVibracion <= 0f)
                return;
            rutinaVibracion = StartCoroutine(VibrarAlDisparar());
        }

        private IEnumerator VibrarAlDisparar()
        {
            OVRInput.SetControllerVibration(Mathf.Clamp01(frecuenciaVibracion),
                Mathf.Clamp01(intensidadVibracion), OVRInput.Controller.RTouch);
            vibracionActiva = true;
            // Tiempo real: el pulso termina aunque la escala de tiempo cambie.
            yield return new WaitForSecondsRealtime(duracionVibracion);
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.RTouch);
            vibracionActiva = false;
            rutinaVibracion = null;
        }

        private void DetenerVibracion()
        {
            if (rutinaVibracion != null)
            {
                StopCoroutine(rutinaVibracion);
                rutinaVibracion = null;
            }
            if (vibracionActiva)
            {
                OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.RTouch);
                vibracionActiva = false;
            }
        }

        private void OnDisable()
        {
            DetenerVibracion();
            gatilloDisparado = false;
            if (mira != null)
                mira.Ocultar();
            if (luzLinterna != null)
                luzLinterna.enabled = false;
        }

        private void OnApplicationPause(bool enPausa)
        {
            if (enPausa)
            {
                DetenerVibracion();
                if (mira != null)
                    mira.Ocultar();
            }
        }

        public void Configurar(Transform boca, ProyectilVR bala, ObjetivoTiro[] objetivos)
        {
            bocaCanon = boca;
            prefabBala = bala;
            objetivosDePrueba = objetivos;
        }

        public void ReiniciarObjetivos()
        {
            DetenerVibracion();
            if (gestorPuntuacion != null)
            {
                gestorPuntuacion.ReiniciarRonda();
                return;
            }

            if (objetivosDePrueba == null)
                return;

            foreach (ObjetivoTiro objetivo in objetivosDePrueba)
                if (objetivo != null)
                    objetivo.Reiniciar();
        }

        public void ConfigurarPuntuacion(GestorPuntuacion gestor)
        {
            gestorPuntuacion = gestor;
        }
    }
}
