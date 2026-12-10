using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GaleriaVR
{
    public sealed class GestorPuntuacion : MonoBehaviour
    {
        [SerializeField, Min(1)] private int puntosPorObjetivo = 10;
        [SerializeField] private ObjetivoTiro[] objetivos;
        [SerializeField] private Text textoPuntuacion;
        [SerializeField] private Text textoProgreso;

        // El conjunto impide puntuar dos veces por la misma lata en una ronda.
        private readonly HashSet<ObjetivoTiro> objetivosContados = new HashSet<ObjetivoTiro>();
        private readonly HashSet<ObjetivoTiro> objetivosConectados = new HashSet<ObjetivoTiro>();
        public int PuntuacionTotal => objetivosContados.Count * Mathf.Max(1, puntosPorObjetivo);
        public int ObjetivosDerribados => objetivosContados.Count;

        private void OnEnable()
        {
            ConectarObjetivos();
        }

        private void OnDisable()
        {
            DesconectarObjetivos();
        }

        public void Configurar(ObjetivoTiro[] listaObjetivos, Text puntuacion, Text progreso)
        {
            DesconectarObjetivos();
            objetivos = listaObjetivos;
            textoPuntuacion = puntuacion;
            textoProgreso = progreso;
            if (Application.isPlaying && isActiveAndEnabled)
                ConectarObjetivos();
            else
                ActualizarMarcador();
        }

        private void ConectarObjetivos()
        {
            DesconectarObjetivos();
            objetivosContados.Clear();
            if (objetivos != null)
                foreach (ObjetivoTiro objetivo in objetivos)
                {
                    if (objetivo == null || !objetivosConectados.Add(objetivo))
                        continue;
                    objetivo.AlDerribarse += RegistrarDerribo;
                    objetivo.AlReiniciarse += RegistrarReinicio;
                    if (objetivo.Derribado)
                        objetivosContados.Add(objetivo);
                }
            ActualizarMarcador();
        }

        private void DesconectarObjetivos()
        {
            foreach (ObjetivoTiro objetivo in objetivosConectados)
                if (objetivo != null)
                {
                    objetivo.AlDerribarse -= RegistrarDerribo;
                    objetivo.AlReiniciarse -= RegistrarReinicio;
                }
            objetivosConectados.Clear();
        }

        private void RegistrarDerribo(ObjetivoTiro objetivo)
        {
            if (objetivo != null && objetivosConectados.Contains(objetivo) && objetivosContados.Add(objetivo))
                ActualizarMarcador();
        }

        private void RegistrarReinicio(ObjetivoTiro objetivo)
        {
            if (objetivo != null && objetivosContados.Remove(objetivo))
                ActualizarMarcador();
        }

        [ContextMenu("Reiniciar ronda (durante Play)")]
        public void ReiniciarRonda()
        {
            if (!Application.isPlaying)
                return;

            // Una bala de la ronda anterior no debe derribar las latas recien recolocadas.
            foreach (ProyectilVR bala in Object.FindObjectsByType<ProyectilVR>())
                if (bala.gameObject.scene == gameObject.scene)
                {
                    bala.gameObject.SetActive(false);
                    Destroy(bala.gameObject);
                }

            if (objetivos != null)
            {
                var reiniciados = new HashSet<ObjetivoTiro>();
                foreach (ObjetivoTiro objetivo in objetivos)
                    if (objetivo != null && reiniciados.Add(objetivo))
                        objetivo.Reiniciar();
            }
            objetivosContados.Clear();
            ActualizarMarcador();
        }

        private void ActualizarMarcador()
        {
            int totalObjetivos = 0;
            if (objetivos != null)
            {
                var unicos = new HashSet<ObjetivoTiro>();
                foreach (ObjetivoTiro objetivo in objetivos)
                    if (objetivo != null)
                        unicos.Add(objetivo);
                totalObjetivos = unicos.Count;
            }

            if (textoPuntuacion != null)
                textoPuntuacion.text = PuntuacionTotal + " PUNTOS";
            if (textoProgreso != null)
                textoProgreso.text = totalObjetivos > 0 && ObjetivosDerribados == totalObjetivos
                    ? "¡Ronda completada!   " + ObjetivosDerribados + "/" + totalObjetivos
                    : "Latas derribadas: " + ObjetivosDerribados + "/" + totalObjetivos;
        }
    }
}
