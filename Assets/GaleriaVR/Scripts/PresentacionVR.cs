using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GaleriaVR
{
    public sealed class PresentacionVR : MonoBehaviour
    {
        [SerializeField] private Texture2D imagen = null;
        [SerializeField, Min(1f)] private float duracion = 3f;

        private GameObject panel;
        private Camera[] camaras;
        private int[] mascaras;
        private CameraClearFlags[] fondos;
        private Color[] colores;
        private ArmaVR[] armas;
        private bool[] armasActivas;
        private bool mostrando;

        private IEnumerator Start()
        {
            OVRCameraRig[] rigs = Object.FindObjectsByType<OVRCameraRig>();
            if (imagen == null || rigs.Length != 1 || rigs[0].centerEyeAnchor == null)
            {
                Debug.LogWarning("PresentacionVR: falta la imagen o el Camera Rig.", this);
                yield break;
            }
            OVRCameraRig rig = rigs[0];
            camaras = rig.GetComponentsInChildren<Camera>(true);
            mascaras = new int[camaras.Length];
            fondos = new CameraClearFlags[camaras.Length];
            colores = new Color[camaras.Length];
            armas = rig.GetComponentsInChildren<ArmaVR>(true);
            armasActivas = new bool[armas.Length];
            for (int i = 0; i < armas.Length; i++)
            {
                armasActivas[i] = armas[i].enabled;
                armas[i].enabled = false;
            }
            for (int i = 0; i < camaras.Length; i++)
            {
                mascaras[i] = camaras[i].cullingMask;
                fondos[i] = camaras[i].clearFlags;
                colores[i] = camaras[i].backgroundColor;
                camaras[i].cullingMask = 1 << 31;
                camaras[i].clearFlags = CameraClearFlags.SolidColor;
                camaras[i].backgroundColor = Color.black;
            }
            mostrando = true;

            panel = new GameObject("Splash de inicio", typeof(RectTransform), typeof(Canvas));
            panel.layer = 31;
            RectTransform rect = (RectTransform)panel.transform;
            rect.SetParent(rig.centerEyeAnchor, false);
            rect.localPosition = new Vector3(0f, 0f, 2f);
            rect.localScale = Vector3.one * 0.001f;
            rect.sizeDelta = new Vector2(1800f, 1800f);
            Canvas canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = rig.centerEyeAnchor.GetComponent<Camera>();
            canvas.sortingOrder = 32760;
            GameObject contenido = new GameObject("Imagen", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            contenido.layer = 31;
            RectTransform imagenRect = (RectTransform)contenido.transform;
            imagenRect.SetParent(rect, false);
            imagenRect.anchorMin = Vector2.zero;
            imagenRect.anchorMax = Vector2.one;
            imagenRect.offsetMin = imagenRect.offsetMax = Vector2.zero;
            RawImage grafico = contenido.GetComponent<RawImage>();
            grafico.texture = imagen;
            grafico.raycastTarget = false;
            Canvas.ForceUpdateCanvases();

            // Contar desde un fotograma presentado, independientemente de Time.timeScale.
            yield return null;
            yield return new WaitForSecondsRealtime(Mathf.Max(1f, duracion));
            Restaurar();
            enabled = false;
        }

        private void Restaurar()
        {
            if (!mostrando)
                return;
            mostrando = false;
            if (panel != null)
                Destroy(panel);
            for (int i = 0; i < camaras.Length; i++)
                if (camaras[i] != null)
                {
                    camaras[i].cullingMask = mascaras[i];
                    camaras[i].clearFlags = fondos[i];
                    camaras[i].backgroundColor = colores[i];
                }
            for (int i = 0; i < armas.Length; i++)
                if (armas[i] != null)
                    armas[i].enabled = armasActivas[i];
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            Restaurar();
        }
    }
}
