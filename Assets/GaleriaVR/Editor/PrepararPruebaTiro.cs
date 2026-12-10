using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GaleriaVR.Editor
{
    public static class PrepararPruebaTiro
    {
        private const string Carpeta = "Assets/GaleriaVR";
        private const string NombrePrueba = "Prueba de tiro";
        private const string NombreArma = "ArmaVR";

        [MenuItem("Galeria VR/Preparar arma y objetivos de prueba")]
        private static void Preparar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Sal de Play antes de preparar la prueba de tiro.");
                return;
            }

            Scene escena = SceneManager.GetActiveScene();
            OVRCameraRig rig = null;
            foreach (OVRCameraRig candidato in Object.FindObjectsByType<OVRCameraRig>())
            {
                if (candidato.gameObject.scene != escena)
                    continue;
                if (rig != null)
                {
                    Debug.LogError("Hay mas de un OVRCameraRig en la escena. Revisa la jerarquia.");
                    return;
                }
                rig = candidato;
            }
            if (rig == null || rig.rightControllerAnchor == null)
            {
                Debug.LogError("Abre la escena con el Camera Rig y Controller Tracking antes de continuar.");
                return;
            }
            foreach (GameObject raiz in escena.GetRootGameObjects())
                if (raiz.name == NombrePrueba)
                {
                    Selection.activeGameObject = raiz;
                    Debug.Log("La prueba ya existe. No se han duplicado el arma ni los objetivos.", raiz);
                    return;
                }
            if (rig.rightControllerAnchor.Find(NombreArma) != null)
            {
                Debug.LogWarning("El anclaje derecho ya contiene ArmaVR. Revisa el arma existente.");
                return;
            }

            GameObject prefabArma = AssetDatabase.LoadAssetAtPath<GameObject>(Carpeta + "/Prefabs/FiveSevenVR.prefab");
            if (prefabArma == null)
            {
                Debug.LogError("No se encuentra el prefab FiveSevenVR. Revisa los assets de la pistola.");
                return;
            }

            CrearCarpeta(Carpeta + "/Materiales");
            CrearCarpeta(Carpeta + "/Prefabs");
            Material lataMaterial = MaterialPersistente("LataAzul", new Color(0.05f, 0.45f, 0.85f));
            Material soporteMaterial = MaterialPersistente("SoporteMarron", new Color(0.30f, 0.17f, 0.08f));
            Material balaMaterial = MaterialPersistente("BalaAmarilla", new Color(1f, 0.8f, 0.1f));
            Material estelaMaterial = MaterialPersistente("Estela", new Color(1f, 0.7f, 0.05f), true);
            ProyectilVR bala = CrearBala(balaMaterial, estelaMaterial);
            GameObject prefabLata = CrearLata(lataMaterial);

            Undo.IncrementCurrentGroup();
            int grupo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Preparar prueba de tiro VR");
            GameObject prueba = new GameObject(NombrePrueba);
            SceneManager.MoveGameObjectToScene(prueba, escena);
            Undo.RegisterCreatedObjectUndo(prueba, "Crear soportes y objetivos");
            prueba.transform.SetPositionAndRotation(rig.transform.position, rig.transform.rotation);
            ObjetivoTiro[] objetivos = new ObjetivoTiro[3];
            for (int i = 0; i < objetivos.Length; i++)
            {
                float x = (i - 1) * 0.85f;
                Pieza(prueba.transform, "Soporte " + (i + 1), PrimitiveType.Cube,
                    new Vector3(x, 0.6f, 3.5f), new Vector3(0.6f, 1.2f, 0.6f), soporteMaterial, true);
                GameObject lata = (GameObject)PrefabUtility.InstantiatePrefab(prefabLata, prueba.transform);
                lata.name = "Lata " + (i + 1);
                lata.transform.localPosition = new Vector3(x, 1.315f, 3.5f);
                objetivos[i] = lata.GetComponent<ObjetivoTiro>();
            }

            GameObject arma = (GameObject)PrefabUtility.InstantiatePrefab(prefabArma, rig.rightControllerAnchor);
            Undo.RegisterCreatedObjectUndo(arma, "Crear arma VR");
            arma.name = NombreArma;
            arma.transform.localPosition = new Vector3(0f, -0.02f, 0.04f);
            arma.transform.localRotation = Quaternion.identity;
            arma.GetComponent<ArmaVR>().Configurar(arma.transform.Find("BocaCanon"), bala, objetivos);
            PrefabUtility.RecordPrefabInstancePropertyModifications(arma.GetComponent<ArmaVR>());
            PrefabUtility.RecordPrefabInstancePropertyModifications(arma.transform);

            // Solo se oculta el modelo derecho, se conserva su anclaje y seguimiento.
            foreach (Transform hijo in rig.rightControllerAnchor)
                if (hijo.gameObject != arma && hijo.name.Contains("Controller Tracking"))
                {
                    Undo.RecordObject(hijo.gameObject, "Ocultar modelo del mando derecho");
                    hijo.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(hijo.gameObject);
                }

            Undo.CollapseUndoOperations(grupo);
            EditorSceneManager.MarkSceneDirty(escena);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = arma;
            Debug.Log("Prueba preparada con Five Seven. Guarda la escena con Ctrl+S. Gatillo derecho: disparar. B: recolocar latas.", arma);
        }

        private static ProyectilVR CrearBala(Material material, Material materialEstela)
        {
            string ruta = Carpeta + "/Prefabs/BalaVR.prefab";
            GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (existente != null)
                return existente.GetComponent<ProyectilVR>();

            GameObject bala = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bala.name = "BalaVR";
            bala.transform.localScale = Vector3.one * 0.025f;
            bala.GetComponent<Renderer>().sharedMaterial = material;
            Rigidbody cuerpo = bala.AddComponent<Rigidbody>();
            cuerpo.mass = 0.02f;
            cuerpo.useGravity = false;
            cuerpo.linearDamping = 0f;
            cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
            bala.AddComponent<ProyectilVR>();
            GameObject rastro = new GameObject("Estela");
            rastro.transform.SetParent(bala.transform, false);
            TrailRenderer estela = rastro.AddComponent<TrailRenderer>();
            estela.sharedMaterial = materialEstela;
            estela.time = 0.07f;
            estela.startWidth = 0.012f;
            estela.endWidth = 0.001f;
            estela.minVertexDistance = 0.03f;
            estela.numCapVertices = 2;
            estela.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            estela.receiveShadows = false;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(bala, ruta);
            Object.DestroyImmediate(bala);
            return prefab.GetComponent<ProyectilVR>();
        }

        private static GameObject CrearLata(Material material)
        {
            string ruta = Carpeta + "/Prefabs/LataPrueba.prefab";
            GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (existente != null)
                return existente;
            GameObject lata = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lata.name = "LataPrueba";
            lata.transform.localScale = Vector3.one * 0.11f;
            lata.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(lata.GetComponent<Collider>());
            lata.AddComponent<BoxCollider>().size = new Vector3(1f, 2f, 1f);
            Rigidbody cuerpo = lata.AddComponent<Rigidbody>();
            cuerpo.mass = 0.12f;
            cuerpo.collisionDetectionMode = CollisionDetectionMode.Continuous;
            cuerpo.interpolation = RigidbodyInterpolation.None;
            lata.AddComponent<ObjetivoTiro>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(lata, ruta);
            Object.DestroyImmediate(lata);
            return prefab;
        }

        private static GameObject Pieza(Transform padre, string nombre, PrimitiveType tipo,
            Vector3 posicion, Vector3 escala, Material material, bool conservarCollider = false)
        {
            GameObject pieza = GameObject.CreatePrimitive(tipo);
            pieza.name = nombre;
            pieza.transform.SetParent(padre, false);
            pieza.transform.localPosition = posicion;
            pieza.transform.localScale = escala;
            pieza.GetComponent<Renderer>().sharedMaterial = material;
            if (!conservarCollider)
                Object.DestroyImmediate(pieza.GetComponent<Collider>());
            return pieza;
        }

        private static Material MaterialPersistente(string nombre, Color color, bool sinIluminacion = false)
        {
            string ruta = Carpeta + "/Materiales/" + nombre + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material != null)
                return material;
            Shader shader = Shader.Find(sinIluminacion ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null)
                throw new System.InvalidOperationException("No se encuentra el shader de URP para " + nombre);
            material = new Material(shader) { name = nombre };
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, ruta);
            return material;
        }

        private static void CrearCarpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta))
                return;
            int separador = ruta.LastIndexOf('/');
            string padre = ruta.Substring(0, separador);
            CrearCarpeta(padre);
            AssetDatabase.CreateFolder(padre, ruta.Substring(separador + 1));
        }
    }
}
