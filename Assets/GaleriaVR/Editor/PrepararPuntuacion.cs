using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GaleriaVR.Editor
{
    public static class PrepararPuntuacion
    {
        [MenuItem("Galeria VR/Anadir puntuacion y marcador")]
        private static void Preparar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Sal de Play antes de preparar el marcador.");
                return;
            }

            Scene escena = SceneManager.GetActiveScene();
            foreach (GestorPuntuacion existente in Object.FindObjectsByType<GestorPuntuacion>(FindObjectsInactive.Include))
                if (existente.gameObject.scene == escena)
                {
                    Selection.activeGameObject = existente.gameObject;
                    Debug.Log("El gestor de puntuacion ya existe. No se ha duplicado el marcador.", existente);
                    return;
                }

            GameObject prueba = null;
            foreach (GameObject raiz in escena.GetRootGameObjects())
                if (raiz.name == "Prueba de tiro")
                    prueba = raiz;
            if (prueba == null)
            {
                Debug.LogError("Abre la escena que contiene Prueba de tiro antes de anadir el marcador.");
                return;
            }

            ObjetivoTiro[] objetivos = prueba.GetComponentsInChildren<ObjetivoTiro>();
            ArmaVR arma = null;
            foreach (ArmaVR candidata in Object.FindObjectsByType<ArmaVR>())
                if (candidata.gameObject.scene == escena)
                {
                    if (arma != null)
                    {
                        Debug.LogError("Hay mas de un ArmaVR en esta escena. Revisa las armas antes de continuar.");
                        return;
                    }
                    arma = candidata;
                }
            if (objetivos.Length == 0 || arma == null)
            {
                Debug.LogError("Faltan las latas o el arma de la prueba de tiro.");
                return;
            }

            // Fuente incluida en Unity: funciona sin importar paquetes de fuentes adicionales.
            Font fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fuente == null)
            {
                Debug.LogError("No se ha podido cargar la fuente del marcador.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int grupo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Anadir puntuacion y marcador VR");
            GameObject raizMarcador = new GameObject("Puntuacion y marcador");
            raizMarcador.transform.SetParent(prueba.transform, false);
            Undo.RegisterCreatedObjectUndo(raizMarcador, "Crear puntuacion y marcador");
            GestorPuntuacion gestor = raizMarcador.AddComponent<GestorPuntuacion>();

            GameObject panel = new GameObject("Marcador World Space", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
            panel.transform.SetParent(raizMarcador.transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.sizeDelta = new Vector2(900f, 300f);
            panelRect.localPosition = new Vector3(0f, 2.15f, 3.55f);
            panelRect.localScale = Vector3.one * 0.0016f;
            Canvas canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.None;
            OVRCameraRig rig = arma.GetComponentInParent<OVRCameraRig>();
            if (rig != null && rig.centerEyeAnchor != null)
                canvas.worldCamera = rig.centerEyeAnchor.GetComponent<Camera>();
            CanvasScaler escalador = panel.GetComponent<CanvasScaler>();
            escalador.dynamicPixelsPerUnit = 10f;
            Image fondo = panel.GetComponent<Image>();
            fondo.color = new Color(0.025f, 0.045f, 0.08f, 0.98f);
            fondo.raycastTarget = false;

            Texto(panelRect, "Titulo", "GALERÍA DE TIRO", fuente, 30, new Vector2(0f, 107f), new Vector2(850f, 48f), Color.white);
            Text puntuacion = Texto(panelRect, "Puntuacion", "0 PUNTOS", fuente, 78,
                new Vector2(0f, 36f), new Vector2(850f, 100f), new Color(1f, 0.78f, 0.22f));
            Text progreso = Texto(panelRect, "Progreso", "Latas derribadas: 0/" + objetivos.Length, fuente, 30,
                new Vector2(0f, -44f), new Vector2(850f, 52f), Color.white);
            Texto(panelRect, "Ayuda", "Cada lata cuenta una vez  ·  B: reiniciar ronda", fuente, 25,
                new Vector2(0f, -108f), new Vector2(850f, 45f), new Color(0.73f, 0.81f, 0.89f));
            gestor.Configurar(objetivos, puntuacion, progreso);
            Undo.RecordObject(arma, "Conectar reinicio de la puntuacion al boton B");
            arma.ConfigurarPuntuacion(gestor);
            PrefabUtility.RecordPrefabInstancePropertyModifications(arma);
            EditorUtility.SetDirty(arma);
            Undo.CollapseUndoOperations(grupo);
            EditorSceneManager.MarkSceneDirty(escena);
            Selection.activeGameObject = panel;
            Debug.Log("Marcador creado: 10 puntos por lata, sin duplicados. B reinicia la ronda y retira las balas en vuelo. Guarda con Ctrl+S.", gestor);
        }

        private static Text Texto(Transform padre, string nombre, string contenido, Font fuente,
            int tamano, Vector2 posicion, Vector2 dimensiones, Color color)
        {
            GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            objeto.transform.SetParent(padre, false);
            RectTransform rect = objeto.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = posicion;
            rect.sizeDelta = dimensiones;
            Text texto = objeto.GetComponent<Text>();
            texto.font = fuente;
            texto.fontSize = tamano;
            texto.fontStyle = FontStyle.Bold;
            texto.alignment = TextAnchor.MiddleCenter;
            texto.color = color;
            texto.horizontalOverflow = HorizontalWrapMode.Wrap;
            texto.verticalOverflow = VerticalWrapMode.Truncate;
            texto.raycastTarget = false;
            texto.supportRichText = false;
            texto.text = contenido;
            return texto;
        }
    }
}
