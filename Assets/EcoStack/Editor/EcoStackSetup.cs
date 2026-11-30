using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoStack.Editor
{
    [InitializeOnLoad]
    public static class EcoStackSetup
    {
        const string ScenePath = "Assets/EcoStack/Scenes/EcoStack.unity";
        const string EditableScenePath = "Assets/EcoStack/Scenes/EcoStack_Editable_V6.unity";

        static EcoStackSetup()
        {
            EditorApplication.delayCall += PrepareActiveEditableScene;
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (scene.path == EditableScenePath)
                EditorApplication.delayCall += PrepareActiveEditableScene;
        }

        static void PrepareActiveEditableScene()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += PrepareActiveEditableScene;
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Scene scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || scene.path != EditableScenePath || scene.isDirty) return;

            EcoStackGame game = Object.FindAnyObjectByType<EcoStackGame>();
            if (game == null || (game.EnvironmentRoot != null && game.ActorsPrepared)) return;

            EcoStackVisualSetup.EnsureMaterial();
            if (game.EnvironmentRoot == null) game.CreateEditableEnvironment();
            if (!game.ActorsPrepared) game.PrepareEditableActors();
            if (!PersistGeneratedResources(game))
            {
                Debug.LogError("Eco-Stack: no se pudo preparar la escena editable; revisa los recursos del proyecto.");
                return;
            }

            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("Eco-Stack: no se pudo guardar la escena editable preparada.");
                return;
            }
            Debug.Log("Eco-Stack: entorno y actores preparados para editar sin Play.");
        }

        [MenuItem("Eco-Stack/Preparar escena para editar sin Play")]
        [MenuItem("Eco-Stack/Abrir escena del juego")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Eco-Stack", "Detén Play antes de preparar la escena editable.", "Aceptar");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(EditableScenePath) == null)
            {
                EcoStackVisualSetup.CreateVisualScene();
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(EditableScenePath, OpenSceneMode.Single);
            EcoStackGame game=Object.FindAnyObjectByType<EcoStackGame>();
            if (game == null)
            {
                game = new GameObject("EcoStack V6").AddComponent<EcoStackGame>();
                EditorSceneManager.MarkSceneDirty(scene);
            }

            EcoStackVisualSetup.EnsureMaterial();
            if (game.EnvironmentRoot == null) game.CreateEditableEnvironment();
            if (!game.ActorsPrepared) game.PrepareEditableActors();
            if (!PersistGeneratedResources(game)) return;

            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
            {
                EditorUtility.DisplayDialog("Eco-Stack", "No se pudo guardar la escena preparada.", "Aceptar");
                return;
            }

            Transform selection = game.EnvironmentRoot != null ? game.EnvironmentRoot : game.transform;
            Selection.activeGameObject = selection.gameObject;
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 3, 20), Quaternion.Euler(15, 0, 0), 22);
            EditorUtility.DisplayDialog("Eco-Stack", "Escena lista para editar sin Play. Despliega Entorno editable y Actores editables en Hierarchy; guarda tus cambios con Ctrl+S.", "Aceptar");
        }

        static bool PersistGeneratedResources(EcoStackGame game)
        {
            const string folder = "Assets/EcoStack/EntornosGuardados";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/EcoStack", "EntornosGuardados");

            HashSet<Object> generated = new HashSet<Object>();
            foreach (Renderer renderer in game.GetComponentsInChildren<Renderer>(true))
                foreach (Material material in renderer.sharedMaterials)
                    if (material != null && !EditorUtility.IsPersistent(material)) generated.Add(material);
            foreach (MeshFilter filter in game.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && !EditorUtility.IsPersistent(filter.sharedMesh)) generated.Add(filter.sharedMesh);

            if (generated.Count == 0) return true;
            Shader containerShader = Resources.Load<Shader>("EcoStackColor");
            if (containerShader == null)
            {
                EditorUtility.DisplayDialog("Eco-Stack", "No se encontró el shader EcoStackColor; no se pudieron guardar los recursos generados.", "Aceptar");
                return false;
            }

            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/RecursosEscena.asset");
            Material container = new Material(containerShader) { name = "Recursos de la escena editable" };
            AssetDatabase.CreateAsset(container, path);
            foreach (Object asset in generated)
                AssetDatabase.AddObjectToAsset(asset, path);
            return true;
        }

        [MenuItem("Eco-Stack/Crear entorno editable sin Play")]
        public static void CreateEditable()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Eco-Stack", "Detén Play antes de crear el entorno editable.", "Aceptar");
                return;
            }
            EcoStackGame game = Object.FindAnyObjectByType<EcoStackGame>();
            if (game == null)
            {
                EditorUtility.DisplayDialog("Eco-Stack", "Abre primero la escena EcoStack.", "Aceptar");
                return;
            }
            if (game.EnvironmentRoot != null)
            {
                Selection.activeGameObject = game.EnvironmentRoot.gameObject;
                EditorUtility.DisplayDialog("Eco-Stack", "El entorno ya está creado. Despliega Entorno editable en Hierarchy para modificarlo.", "Aceptar");
                return;
            }
            Undo.RecordObject(game,"Crear entorno editable");
            game.CreateEditableEnvironment();
            Undo.RegisterCreatedObjectUndo(game.EnvironmentRoot.gameObject,"Crear entorno editable");
            if (!PersistGeneratedResources(game)) return;
            AssetDatabase.SaveAssets();
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            Selection.activeGameObject = game.EnvironmentRoot.gameObject;
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0,3,20),Quaternion.Euler(15,0,0),18);
            EditorUtility.DisplayDialog("Entorno creado", "Ya puedes editarlo en Scene. Guarda con Ctrl+S. Durante Play se usará este entorno guardado.", "Aceptar");
        }

        [MenuItem("Eco-Stack/Agregar escena a Build Settings")]
        public static void AddBuildScene()
        {
            string currentPath=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if(string.IsNullOrEmpty(currentPath)) { EditorUtility.DisplayDialog("Eco-Stack","Guarda primero tu escena.","Aceptar"); return; }
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int index = scenes.FindIndex(scene => scene.path == currentPath);
            if (index < 0) scenes.Add(new EditorBuildSettingsScene(currentPath, true));
            else scenes[index].enabled = true;
            EditorBuildSettings.scenes = scenes.ToArray();
            EditorUtility.DisplayDialog("Eco-Stack", "Escena agregada. Para exportar solo este juego, deja EcoStack como primera y única escena habilitada en tu perfil de compilación.", "Aceptar");
        }
    }
}
