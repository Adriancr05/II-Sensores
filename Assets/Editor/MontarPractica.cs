using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MontarPractica
{
    private const string Pack = "Assets/RFA/";
    private const string EscenaSensores = "Assets/Scenes/Sensores.unity";
    private const string EscenaPersonaje = "Assets/Scenes/Personaje.unity";
    private const string Controlador = "Assets/Personaje.controller";
    private const string Registro = "Builds/practica_log.txt";

    [InitializeOnLoadMethod]
    private static void AlCargar() => EditorApplication.delayCall += () =>
    {
        if (!File.Exists(EscenaPersonaje) && !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorSceneManager.GetActiveScene().isDirty)
            Montar();
    };

    private static void Log(string mensaje)
    {
        Directory.CreateDirectory("Builds");
        File.AppendAllText(Registro, $"{DateTime.Now:HH:mm:ss} {mensaje}\n");
        Debug.Log(mensaje);
    }

    [MenuItem("Practica/1. Montar escenas")]
    public static void Montar()
    {
        try
        {
            PonerEnBucle("Idle", "RunForward", "RunBackward", "RunLeft", "RunRight",
                "RunForwardLeft", "RunForwardRight");
            var controlador = CrearControlador();
            CrearEscenaSensores();
            CrearEscenaPersonaje(controlador);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(EscenaPersonaje, true),
                new EditorBuildSettingsScene(EscenaSensores, true)
            };
            AssetDatabase.SaveAssets();
            Log("MONTAJE OK");
        }
        catch (Exception e) { Log("ERROR montaje: " + e); }
    }

    private static string RutaClip(string nombre) => $"{Pack}Common/Animations/RFA_{nombre}.fbx";

    private static AnimationClip Clip(string nombre) =>
        AssetDatabase.LoadAllAssetsAtPath(RutaClip(nombre))
            .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));

    // El pack trae Idle sin bucle: se fuerza en las animaciones continuas.
    private static void PonerEnBucle(params string[] nombres)
    {
        foreach (var nombre in nombres)
        {
            var importador = (ModelImporter)AssetImporter.GetAtPath(RutaClip(nombre));
            var clips = importador.clipAnimations.Length > 0
                ? importador.clipAnimations : importador.defaultClipAnimations;
            foreach (var clip in clips) clip.loopTime = true;
            importador.clipAnimations = clips;
            importador.SaveAndReimport();
        }
    }

    private static AnimatorController CrearControlador()
    {
        var c = AnimatorController.CreateAnimatorControllerAtPath(Controlador);
        c.AddParameter("Direccion", AnimatorControllerParameterType.Int);
        c.AddParameter("Muerto", AnimatorControllerParameterType.Bool);
        c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        var sm = c.layers[0].stateMachine;

        AnimatorState Estado(string nombre)
        {
            var s = sm.AddState(nombre);
            s.motion = Clip(nombre);
            return s;
        }

        // El orden coincide con el parámetro Direccion.
        var mov = new[]
        {
            Estado("Idle"), Estado("RunForward"), Estado("RunBackward"), Estado("RunLeft"),
            Estado("RunRight"), Estado("RunForwardLeft"), Estado("RunForwardRight")
        };
        sm.defaultState = mov[0];
        for (int i = 0; i < mov.Length; i++)
            for (int j = 0; j < mov.Length; j++)
            {
                if (i == j) continue;
                var t = mov[i].AddTransition(mov[j]);
                t.hasExitTime = false;
                t.duration = 0.1f;
                t.AddCondition(AnimatorConditionMode.Equals, j, "Direccion");
            }

        void Accion(string nombre)
        {
            var s = Estado(nombre);
            var entrada = sm.AddAnyStateTransition(s);
            entrada.hasExitTime = false;
            entrada.duration = 0.05f;
            entrada.canTransitionToSelf = false;
            entrada.AddCondition(AnimatorConditionMode.If, 0, nombre);
            entrada.AddCondition(AnimatorConditionMode.IfNot, 0, "Muerto");
            var salida = s.AddTransition(mov[0]);
            salida.hasExitTime = true;
            salida.exitTime = 0.9f;
            salida.duration = 0.1f;
        }
        Accion("Attack");
        Accion("Jump");

        var muerte = Estado("Death");
        var morir = sm.AddAnyStateTransition(muerte);
        morir.hasExitTime = false;
        morir.canTransitionToSelf = false;
        morir.AddCondition(AnimatorConditionMode.If, 0, "Muerto");
        var revivir = muerte.AddTransition(mov[0]);
        revivir.hasExitTime = false;
        revivir.AddCondition(AnimatorConditionMode.IfNot, 0, "Muerto");
        return c;
    }

    private static void CrearEscenaSensores()
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        new GameObject("Sensores").AddComponent<SensoresUI>();
        EditorSceneManager.SaveScene(escena, EscenaSensores);
    }

    private static Material CrearMaterial(string ruta, Color color, Texture textura)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", textura);
        m.SetFloat("_Smoothness", 0f);
        m.SetFloat("_EnvironmentReflections", 0f);
        m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    private static void CrearEscenaPersonaje(AnimatorController controlador)
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        suelo.transform.localScale = new Vector3(10f, 1f, 10f);
        suelo.GetComponent<Renderer>().sharedMaterial =
            CrearMaterial("Assets/Suelo.mat", new Color(0.3f, 0.5f, 0.3f), null);

        // Referencia visual del norte (+Z).
        var norte = GameObject.CreatePrimitive(PrimitiveType.Cube);
        norte.name = "MarcaNorte";
        norte.transform.position = new Vector3(0f, 1f, 12f);
        norte.GetComponent<Renderer>().sharedMaterial =
            CrearMaterial("Assets/Norte.mat", Color.red, null);

        var personaje = new GameObject("Personaje");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "URP/Models/RFA_Model.fbx");
        var modelo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        modelo.transform.SetParent(personaje.transform, false);

        var animator = modelo.GetComponent<Animator>();
        if (animator == null) animator = modelo.AddComponent<Animator>();
        animator.runtimeAnimatorController = controlador;
        animator.applyRootMotion = false;

        var logica = new SerializedObject(personaje.AddComponent<PersonajeSensores>());
        logica.FindProperty("animator").objectReferenceValue = animator;
        logica.ApplyModifiedPropertiesWithoutUndo();

        var camara = Camera.main.transform;
        camara.position = new Vector3(0f, 3f, -4.5f);
        camara.rotation = Quaternion.Euler(24f, 0f, 0f);

        EditorSceneManager.SaveScene(escena, EscenaPersonaje);
    }

    [MenuItem("Practica/2. Compilar APKs")]
    public static void Compilar()
    {
        Construir(EscenaPersonaje, "com.ull.ii.personaje", "Personaje", UIOrientation.LandscapeLeft);
        Construir(EscenaSensores, "com.ull.ii.sensores", "Sensores", UIOrientation.Portrait);
    }

    private static void Construir(string escena, string id, string nombre, UIOrientation orientacion)
    {
        try
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id);
            PlayerSettings.productName = nombre;
            PlayerSettings.defaultInterfaceOrientation = orientacion;
            Directory.CreateDirectory("Builds");
            var informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { escena },
                locationPathName = $"Builds/{nombre}.apk",
                target = BuildTarget.Android
            });
            var r = informe.summary;
            Log($"APK {nombre}: {r.result}, errores {r.totalErrors}");
            if (r.result == BuildResult.Succeeded)
            {
                Directory.CreateDirectory("Apk");
                File.Copy($"Builds/{nombre}.apk", $"Apk/{nombre}.apk", true);
            }
            if (r.result != BuildResult.Succeeded)
                foreach (var m in informe.steps.SelectMany(s => s.messages)
                             .Where(m => m.type == LogType.Error))
                    Log("  " + m.content);
        }
        catch (Exception e) { Log($"ERROR APK {nombre}: {e}"); }
    }
}
