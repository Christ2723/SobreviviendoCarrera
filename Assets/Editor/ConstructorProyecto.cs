using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

//Construye automáticamente todo "Sobreviviendo a la Carrera": arte en pixel art (personajes, profesores,
//enemigos, objetos, atlas de baldosas), materiales, sonidos, música y las 4 escenas con su interfaz.
//Se ejecuta desde el menú "Carrera" de Unity o por línea de comandos (-executeMethod ConstructorProyecto.ConstruirTodo).
public static partial class ConstructorProyecto {

	static readonly string[] escenas = { Escenas.MENU, Escenas.MEJORAS, Escenas.PARTIDA, Escenas.FINAL };

	[MenuItem("Carrera/Construir todo")]
	public static void ConstruirTodo() {
		foreach (var carpeta in new[] { "Scenes", "Texturas", "Materiales", "Audio", "Resources", "Sprites" })
			if (!AssetDatabase.IsValidFolder("Assets/" + carpeta)) AssetDatabase.CreateFolder("Assets", carpeta);

		ConfigurarProyecto();
		var b = CrearBiblioteca();
		CrearSonidoPrefab();
		AssetDatabase.SaveAssets();

		CrearEscenaMenu(b);
		CrearEscenaMejoras(b);
		CrearEscenaPartida(b);
		CrearEscenaFinal(b);
		EditorBuildSettings.scenes = escenas.Select(e => new EditorBuildSettingsScene("Assets/Scenes/" + e + ".unity", true)).ToArray();
		AssetDatabase.SaveAssets();
		EditorSceneManager.OpenScene("Assets/Scenes/" + Escenas.MENU + ".unity");
		Debug.Log("ConstructorProyecto: todo construido");
	}

	[MenuItem("Carrera/Solo escenas")]
	public static void SoloEscenas() {
		var b = AssetDatabase.LoadAssetAtPath<Biblioteca>("Assets/Resources/Biblioteca.asset");
		CrearEscenaMenu(b);
		CrearEscenaMejoras(b);
		CrearEscenaPartida(b);
		CrearEscenaFinal(b);
		EditorBuildSettings.scenes = escenas.Select(e => new EditorBuildSettingsScene("Assets/Scenes/" + e + ".unity", true)).ToArray();
		AssetDatabase.SaveAssets();
		EditorSceneManager.OpenScene("Assets/Scenes/" + Escenas.MENU + ".unity");
	}

	[MenuItem("Carrera/Compilar Windows")]
	public static void CompilarWindows() => Compilar(BuildTarget.StandaloneWindows64, "Builds/Windows/SobreviviendoCarrera.exe");

	[MenuItem("Carrera/Compilar WebGL")]
	public static void CompilarWebGL() {
		//página propia (Assets/WebGLTemplates/Carrera): se ajusta a la ventana y guarda el progreso en el navegador
		PlayerSettings.WebGL.template = "PROJECT:Carrera";
		PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
		Compilar(BuildTarget.WebGL, "Builds/WebGL");
	}

	static void Compilar(BuildTarget destino, string ruta) {
		var opciones = new BuildPlayerOptions {
			scenes = escenas.Select(e => "Assets/Scenes/" + e + ".unity").ToArray(),
			locationPathName = ruta,
			target = destino,
			options = BuildOptions.None
		};
		var reporte = BuildPipeline.BuildPlayer(opciones);
		Debug.Log("ConstructorProyecto: build " + destino + " " + reporte.summary.result + " " + reporte.summary.totalSize / (1024 * 1024) + " MB");
		if (reporte.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
	}

	// ------------------------------------------------ Proyecto

	static void ConfigurarProyecto() {
		PlayerSettings.productName = "Sobreviviendo a la Carrera";
		PlayerSettings.defaultScreenWidth = 1280;
		PlayerSettings.defaultScreenHeight = 720;
		PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
		PlayerSettings.resizableWindow = true;
		PlayerSettings.defaultWebScreenWidth = 1280;
		PlayerSettings.defaultWebScreenHeight = 720;
		PlayerSettings.runInBackground = true;
		PlayerSettings.colorSpace = ColorSpace.Gamma;
		PlayerSettings.SplashScreen.show = false;
		PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
		PlayerSettings.WebGL.decompressionFallback = false;
		PlayerSettings.WebGL.template = "PROJECT:Carrera";
		var nombres = QualitySettings.names;
		int actual = QualitySettings.GetQualityLevel();
		for (int i = 0; i < nombres.Length; i++) {
			QualitySettings.SetQualityLevel(i, false);
			QualitySettings.shadows = ShadowQuality.Disable;
			QualitySettings.antiAliasing = 0;
			QualitySettings.vSyncCount = 1;
		}
		QualitySettings.SetQualityLevel(actual, false);
	}

	// ------------------------------------------------ Arte

	static Biblioteca CrearBiblioteca() {
		const string ruta = "Assets/Resources/Biblioteca.asset";
		var b = AssetDatabase.LoadAssetAtPath<Biblioteca>(ruta);
		if (b == null) {
			b = ScriptableObject.CreateInstance<Biblioteca>();
			AssetDatabase.CreateAsset(b, ruta);
		}
		b.atlas = CrearAtlas();
		CrearMateriales(b);
		b.personajes = Estudiantes().Select(CrearEstudiante).ToArray();
		b.jefes = Profesores().Select(CrearProfesor).ToArray();
		b.enemigos = CrearEnemigos();
		CrearEfectos(b);
		CrearObjetos(b);
		CrearInterfaz(b);
		EditorUtility.SetDirty(b);
		AssetDatabase.SaveAssets();
		return b;
	}

	static Material Mat(string nombre, string shader, Texture tex = null) {
		string ruta = "Assets/Materiales/" + nombre + ".mat";
		var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
		var s = Shader.Find(shader);
		if (s == null) throw new System.Exception("No se encontró el shader " + shader);
		if (m == null) {
			m = new Material(s);
			AssetDatabase.CreateAsset(m, ruta);
		}
		m.shader = s;
		if (tex != null) m.mainTexture = tex;
		EditorUtility.SetDirty(m);
		return m;
	}

	static void CrearMateriales(Biblioteca b) {
		b.matMundo = Mat("Mundo", "Carrera/Mundo", b.atlas);
		b.matSprite = Mat("Sprite", "Carrera/Sprite");
		b.matTransparente = Mat("Transparente", "Carrera/Transparente");
		b.matTransparente.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
		b.matEncima = Mat("Encima", "Carrera/Transparente");
		b.matEncima.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
		b.matEncima.renderQueue = 3500;
		b.matSilueta = Mat("Silueta", "Carrera/Silueta");
		b.matLinea = Mat("Linea", "Carrera/Transparente");
		b.matLinea.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
	}

	// ------------------------------------------------ Escenas: utilidades

	static void NuevaEscena() {
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
		RenderSettings.ambientLight = Color.white;
		RenderSettings.skybox = null;
	}

	static CamaraIso NuevaCamara(Color fondo) {
		var go = new GameObject("Camara");
		go.tag = "MainCamera";
		var cam = go.AddComponent<Camera>();
		cam.orthographic = true;
		cam.clearFlags = CameraClearFlags.SolidColor;
		cam.backgroundColor = fondo;
		go.AddComponent<AudioListener>();
		var ci = go.AddComponent<CamaraIso>();
		ci.cam = cam;
		ci.fondo = fondo;
		go.transform.rotation = Quaternion.Euler(Iso.INCLINACION, Iso.GIRO, 0f);
		return ci;
	}

	static void GuardarEscena(string nombre) {
		var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
		EditorSceneManager.SaveScene(escena, "Assets/Scenes/" + nombre + ".unity");
	}
}
