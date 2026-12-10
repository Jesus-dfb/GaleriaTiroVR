using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GaleriaVR.Editor
{
    public static class MontarPatioIndustrial
    {
        private const string Industrial = "Assets/ThirdParty/Kenney/Industrial/Models/";
        private const string Survival = "Assets/ThirdParty/Kenney/Survival/Models/";
        private const string Destino = "Assets/GaleriaVR/Prefabs/Escenario";
        private const string Materiales = "Assets/GaleriaVR/Materiales/Escenario";
        private const string Hormigon = "Assets/ThirdParty/ambientCG/Concrete034/Concrete034_1K-JPG_";
        private const string Cielo = "Assets/ThirdParty/PolyHaven/kloppenheim_06_puresky_2k.hdr";

        [MenuItem("Galeria VR/Montar patio industrial")]
        public static void Montar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Sal de Play antes de montar el patio.");
                return;
            }
            Scene escena = SceneManager.GetActiveScene();
            GameObject prueba = null;
            GameObject sueloAnterior = null;
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                if (raiz.name == "Patio industrial")
                {
                    Selection.activeGameObject = raiz;
                    Debug.Log("El patio ya existe. Se conserva el montaje actual.", raiz);
                    return;
                }
                if (raiz.name == "Prueba de tiro") prueba = raiz;
                if (raiz.name == "Suelo") sueloAnterior = raiz;
            }
            if (prueba == null)
            {
                Debug.LogError("Abre SampleScene con la galeria de tiro antes de montar el patio.");
                return;
            }
            ObjetivoTiro[] objetivos = prueba.GetComponentsInChildren<ObjetivoTiro>();
            if (objetivos.Length != 3)
            {
                Debug.LogError("Este montaje espera las tres latas de la prueba de tiro.");
                return;
            }
            Array.Sort(objetivos, (a, b) => string.CompareOrdinal(a.name, b.name));

            string[] modelos = { Industrial + "building-a.fbx", Industrial + "building-b.fbx",
                Industrial + "building-f.fbx", Industrial + "shipping-container-a.fbx",
                Industrial + "shipping-container-b.fbx", Industrial + "water-tower.fbx",
                Survival + "barrel.fbx", Survival + "box.fbx", Survival + "box-large.fbx",
                Survival + "fence-fortified.fbx" };
            foreach (string ruta in modelos)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ruta) == null)
                {
                    Debug.LogError("Falta importar el modelo: " + ruta);
                    return;
                }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(Hormigon + "Color.jpg") == null
                || AssetDatabase.LoadAssetAtPath<Texture>(Cielo) == null)
            {
                Debug.LogError("Faltan las texturas importadas del suelo o del cielo.");
                return;
            }

            CrearCarpeta(Destino);
            CrearCarpeta(Materiales);
            Material industrial = CrearMaterialKenney("KenneyIndustrial", Industrial + "Textures/colormap.png");
            Material survival = CrearMaterialKenney("KenneySurvival", Survival + "Textures/colormap.png");
            Material hormigon = CrearHormigon();
            Material skybox = CrearCielo();
            Material amarillo = CrearMaterialLit("MarcasAmarillas", new Color(1f, 0.62f, 0.04f));
            GameObject almacenFondo = CrearPrefabModelo("AlmacenFondo", modelos[0], industrial, 5f);
            GameObject almacenDerecha = CrearPrefabModelo("AlmacenDerecha", modelos[1], industrial, 4.5f);
            GameObject fabricaIzquierda = CrearPrefabModelo("FabricaIzquierda", modelos[2], industrial, 5.5f);
            GameObject contenedorNaranja = CrearPrefabModelo("ContenedorNaranja", modelos[3], industrial, 2.5f);
            GameObject contenedorAzul = CrearPrefabModelo("ContenedorAzul", modelos[4], industrial, 2.5f);
            GameObject torre = CrearPrefabModelo("TorreDeAgua", modelos[5], industrial, 6.5f);
            GameObject barril = CrearPrefabModelo("Barril", modelos[6], survival, 1.2f);
            GameObject caja = CrearPrefabModelo("Caja", modelos[7], survival, 0.6f);
            GameObject cajaGrande = CrearPrefabModelo("CajaGrande", modelos[8], survival, 0.65f);
            GameObject valla = CrearPrefabModelo("VallaIndustrial", modelos[9], survival, 1.55f);
            GameObject suelo = CrearPrefabSuelo(hormigon);

            Undo.IncrementCurrentGroup();
            int grupo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Montar patio industrial");
            GameObject patio = new GameObject("Patio industrial");
            SceneManager.MoveGameObjectToScene(patio, escena);
            patio.transform.SetPositionAndRotation(prueba.transform.position, prueba.transform.rotation);
            Undo.RegisterCreatedObjectUndo(patio, "Crear patio industrial");
            Transform edificios = Grupo(patio.transform, "Almacenes y contenedores");
            Transform cerramiento = Grupo(patio.transform, "Cerramiento");
            Transform soportes = Grupo(patio.transform, "Soportes de las latas");
            Transform decoracion = Grupo(patio.transform, "Carga y almacenaje");

            Colocar(suelo, patio.transform, "Suelo de hormigon", Vector3.zero);
            Colocar(almacenFondo, edificios, "Almacen del fondo", new Vector3(0f, 0f, 12.5f));
            Colocar(fabricaIzquierda, edificios, "Fabrica izquierda", new Vector3(-9f, 0f, 5.5f), 90f);
            Colocar(almacenDerecha, edificios, "Almacen derecho", new Vector3(9f, 0f, 8f), -90f);
            Colocar(contenedorNaranja, edificios, "Parapeto detras de las dianas", new Vector3(0f, 0f, 6.9f), 90f);
            Colocar(contenedorAzul, edificios, "Contenedor lateral izquierdo", new Vector3(-8.2f, 0f, -2f));
            Colocar(contenedorNaranja, edificios, "Contenedor lateral derecho", new Vector3(8.2f, 0f, -1.5f));
            Colocar(torre, edificios, "Torre de agua", new Vector3(6.7f, 0f, 14f));

            // Ancho medido del prefab: los tramos se enlazan sin solaparse.
            float paso = valla.GetComponent<BoxCollider>().size.x;
            for (int i = 0; i < 10; i++)
            {
                float z = -3.5f + i * paso;
                Colocar(valla, cerramiento, "Valla izquierda " + (i + 1), new Vector3(-5.8f, 0f, z), 90f);
                Colocar(valla, cerramiento, "Valla derecha " + (i + 1), new Vector3(5.8f, 0f, z), -90f);
            }
            for (int i = 0; i < 8; i++)
                Colocar(valla, cerramiento, "Valla de fondo " + (i + 1), new Vector3((i - 3.5f) * paso, 0f, 9.8f));

            for (int i = 0; i < objetivos.Length; i++)
            {
                float x = (i - 1) * 1.45f;
                // Se conservan las mismas latas y referencias del gestor de puntuacion.
                Undo.RecordObject(objetivos[i].transform, "Separar las latas sobre sus soportes");
                Vector3 posicion = objetivos[i].transform.localPosition;
                posicion.x = x;
                posicion.y = 1.315f;
                posicion.z = 3.5f;
                objetivos[i].transform.localPosition = posicion;
                PrefabUtility.RecordPrefabInstancePropertyModifications(objetivos[i].transform);
                if (i == 1)
                {
                    Colocar(caja, soportes, "Caja inferior central", new Vector3(x, 0f, 3.5f));
                    Colocar(caja, soportes, "Caja superior central", new Vector3(x, 0.6f, 3.5f));
                }
                else
                    Colocar(barril, soportes, "Barril de tiro " + (i + 1), new Vector3(x, 0f, 3.5f));
            }
            foreach (Transform hijo in prueba.transform)
                if (hijo.name.StartsWith("Soporte ", StringComparison.Ordinal))
                    Desactivar(hijo.gameObject);
            if (sueloAnterior != null) Desactivar(sueloAnterior);

            Colocar(cajaGrande, decoracion, "Carga izquierda 1", new Vector3(-3.9f, 0f, 5.9f), 12f);
            Colocar(cajaGrande, decoracion, "Carga izquierda 2", new Vector3(-3.9f, 0.65f, 5.9f), 12f);
            Colocar(caja, decoracion, "Caja auxiliar", new Vector3(-3.7f, 0f, 4.7f), -8f);
            Colocar(barril, decoracion, "Barril auxiliar 1", new Vector3(3.9f, 0f, 6f));
            Colocar(barril, decoracion, "Barril auxiliar 2", new Vector3(4.2f, 0f, 7f));
            Transform marcas = Grupo(patio.transform, "Zona de tiro");
            Marca(marcas, "Linea delantera", new Vector3(0f, 0.008f, 0.75f), new Vector3(1.7f, 0.01f, 0.035f), amarillo);
            Marca(marcas, "Linea izquierda", new Vector3(-0.85f, 0.008f, 0f), new Vector3(0.035f, 0.01f, 1.5f), amarillo);
            Marca(marcas, "Linea derecha", new Vector3(0.85f, 0.008f, 0f), new Vector3(0.035f, 0.01f, 1.5f), amarillo);

            RenderSettings.skybox = skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.49f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.25f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = 48f;
            RenderSettings.fogColor = new Color(0.69f, 0.75f, 0.81f);
            foreach (Light luz in Object.FindObjectsByType<Light>())
                if (luz.gameObject.scene == escena && luz.type == LightType.Directional)
                {
                    Undo.RecordObject(luz, "Ajustar luz del patio");
                    Undo.RecordObject(luz.transform, "Orientar el sol");
                    luz.intensity = 1.2f;
                    luz.color = new Color(1f, 0.97f, 0.91f);
                    luz.transform.rotation = Quaternion.Euler(45f, -25f, 0f);
                    RenderSettings.sun = luz;
                    break;
                }
            Physics.SyncTransforms();
            Undo.CollapseUndoOperations(grupo);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(escena);
            Selection.activeGameObject = patio;
            Debug.Log("Patio industrial montado con prefabs de Kenney, suelo de ambientCG y cielo de Poly Haven. " +
                      "Las tres latas conservan el gestor, el arma y el reinicio con B. Guarda con Ctrl+S.", patio);
        }

        private static GameObject CrearPrefabModelo(string nombre, string rutaModelo, Material material, float altura)
        {
            string rutaPrefab = Destino + "/" + nombre + ".prefab";
            GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (existente != null) return existente;
            GameObject raiz = new GameObject(nombre);
            try
            {
                GameObject modelo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(rutaModelo), raiz.transform);
                Renderer[] renderers = modelo.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) throw new InvalidOperationException("Modelo sin malla: " + rutaModelo);
                Bounds limites = Limites(renderers);
                if (limites.size.y < 0.001f) throw new InvalidOperationException("Altura invalida: " + rutaModelo);
                modelo.transform.localScale *= altura / limites.size.y;
                limites = Limites(renderers);
                modelo.transform.position -= new Vector3(limites.center.x, limites.min.y, limites.center.z);
                limites = Limites(renderers);
                foreach (Renderer renderer in renderers)
                {
                    Material[] slots = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                    for (int i = 0; i < slots.Length; i++) slots[i] = material;
                    renderer.sharedMaterials = slots;
                }
                BoxCollider collider = raiz.AddComponent<BoxCollider>();
                collider.center = raiz.transform.InverseTransformPoint(limites.center);
                collider.size = limites.size;
                return PrefabUtility.SaveAsPrefabAsset(raiz, rutaPrefab);
            }
            finally { Object.DestroyImmediate(raiz); }
        }

        private static Bounds Limites(Renderer[] renderers)
        {
            Bounds limites = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) limites.Encapsulate(renderers[i].bounds);
            return limites;
        }

        private static GameObject CrearPrefabSuelo(Material material)
        {
            string ruta = Destino + "/SueloHormigon.prefab";
            GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (existente != null) return existente;
            GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            try
            {
                suelo.name = "SueloHormigon";
                suelo.transform.localScale = new Vector3(10f, 1f, 10f);
                Renderer renderer = suelo.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return PrefabUtility.SaveAsPrefabAsset(suelo, ruta);
            }
            finally { Object.DestroyImmediate(suelo); }
        }

        private static Material CrearMaterialKenney(string nombre, string textura)
        {
            TextureImporter importer = AssetImporter.GetAtPath(textura) as TextureImporter;
            if (importer != null && (importer.filterMode != FilterMode.Point || importer.mipmapEnabled))
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            Material material = CrearMaterialLit(nombre, Color.white);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textura));
            material.SetFloat("_Smoothness", 0.18f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CrearHormigon()
        {
            string normal = Hormigon + "NormalGL.jpg";
            TextureImporter importer = AssetImporter.GetAtPath(normal) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            Material material = CrearMaterialLit("HormigonPatio", new Color(0.62f, 0.65f, 0.68f));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Hormigon + "Color.jpg"));
            material.SetTextureScale("_BaseMap", new Vector2(50f, 50f));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            material.SetTextureScale("_BumpMap", new Vector2(50f, 50f));
            material.SetFloat("_BumpScale", 0.35f);
            material.SetFloat("_Smoothness", 0.12f);
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CrearCielo()
        {
            TextureImporter importer = AssetImporter.GetAtPath(Cielo) as TextureImporter;
            if (importer != null && (importer.textureShape != TextureImporterShape.Texture2D || importer.maxTextureSize > 2048))
            {
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            string ruta = Materiales + "/CieloPatio.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material == null)
            {
                Shader shader = Shader.Find("Skybox/Panoramic");
                if (shader == null) throw new InvalidOperationException("No se encuentra Skybox/Panoramic.");
                material = new Material(shader) { name = "CieloPatio" };
                AssetDatabase.CreateAsset(material, ruta);
            }
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Cielo));
            material.SetFloat("_Exposure", 0.65f);
            material.SetFloat("_Rotation", 135f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CrearMaterialLit(string nombre, Color color)
        {
            string ruta = Materiales + "/" + nombre + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("No se encuentra el shader de URP.");
            material = new Material(shader) { name = nombre };
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, ruta);
            return material;
        }

        private static GameObject Colocar(GameObject prefab, Transform padre, string nombre, Vector3 posicion, float giro = 0f)
        {
            GameObject objeto = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            objeto.name = nombre;
            objeto.transform.localPosition = posicion;
            objeto.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(objeto);
            PrefabUtility.RecordPrefabInstancePropertyModifications(objeto.transform);
            return objeto;
        }

        private static Transform Grupo(Transform padre, string nombre)
        {
            Transform grupo = new GameObject(nombre).transform;
            grupo.SetParent(padre, false);
            return grupo;
        }

        private static void Marca(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material)
        {
            GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
            objeto.name = nombre;
            objeto.transform.SetParent(padre, false);
            objeto.transform.localPosition = posicion;
            objeto.transform.localScale = escala;
            objeto.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(objeto.GetComponent<Collider>());
        }

        private static void Desactivar(GameObject objeto)
        {
            Undo.RecordObject(objeto, "Conservar desactivado el elemento provisional");
            objeto.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(objeto);
        }

        private static void CrearCarpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            int indice = ruta.LastIndexOf('/');
            string padre = ruta.Substring(0, indice);
            CrearCarpeta(padre);
            AssetDatabase.CreateFolder(padre, ruta.Substring(indice + 1));
        }
    }
}
