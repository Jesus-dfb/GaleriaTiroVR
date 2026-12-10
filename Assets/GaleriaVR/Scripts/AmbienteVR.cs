using System.Collections;
using UnityEngine;

namespace GaleriaVR
{
    public sealed class AmbienteVR : MonoBehaviour
    {
        [Header("Musica de fondo")]
        [SerializeField] private AudioClip musica = null;
        [SerializeField, Range(0f, 1f)] private float volumenMusica = 0.12f;
        [Header("Pajaros del patio")]
        [SerializeField] private AudioClip[] trinos = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float volumenPajaros = 0.25f;
        [SerializeField] private Vector2 pausaEntreTrinos = new Vector2(3f, 7f);

        private AudioSource fuenteMusica;
        private AudioSource fuentePajaros;
        private Coroutine rutinaPajaros;

        private void Awake()
        {
            fuenteMusica = CrearFuente("Musica", Vector3.zero);
            fuenteMusica.clip = musica;
            fuenteMusica.loop = true;
            fuenteMusica.volume = volumenMusica;
            fuenteMusica.spatialBlend = 0f;

            // Los trinos llegan desde un lateral del patio, por encima de la valla.
            fuentePajaros = CrearFuente("Pajaros", new Vector3(-4f, 3f, 4f));
            fuentePajaros.volume = volumenPajaros;
            fuentePajaros.spatialBlend = 1f;
            fuentePajaros.minDistance = 6f;
            fuentePajaros.maxDistance = 30f;
            fuentePajaros.rolloffMode = AudioRolloffMode.Logarithmic;
        }

        private AudioSource CrearFuente(string nombre, Vector3 posicion)
        {
            GameObject soporte = new GameObject(nombre);
            soporte.transform.SetParent(transform, false);
            soporte.transform.localPosition = posicion;
            AudioSource fuente = soporte.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.dopplerLevel = 0f;
            fuente.priority = 200;
            return fuente;
        }

        private void OnEnable()
        {
            if (musica != null)
                fuenteMusica.Play();
            if (trinos.Length > 0)
                rutinaPajaros = StartCoroutine(ReproducirPajaros());
        }

        private IEnumerator ReproducirPajaros()
        {
            while (true)
            {
                float minima = Mathf.Max(0.1f, pausaEntreTrinos.x);
                float maxima = Mathf.Max(minima, pausaEntreTrinos.y);
                yield return new WaitForSeconds(Random.Range(minima, maxima));
                AudioClip trino = trinos[Random.Range(0, trinos.Length)];
                if (trino == null)
                    continue;
                fuentePajaros.PlayOneShot(trino);
                yield return new WaitForSeconds(trino.length);
            }
        }

        private void OnDisable()
        {
            if (rutinaPajaros != null)
            {
                StopCoroutine(rutinaPajaros);
                rutinaPajaros = null;
            }
            if (fuenteMusica != null)
                fuenteMusica.Stop();
            if (fuentePajaros != null)
                fuentePajaros.Stop();
        }
    }
}
