using UnityEngine;
using UnityEngine.UI;

//Cámara ortográfica isométrica (30° de inclinación, 45° de giro) que sigue al personaje.
//Dibuja a una textura de baja resolución (270 píxeles de alto) que se amplía sin suavizado:
//así todo el mundo 3D se ve como pixel art.
[RequireComponent(typeof(Camera))]
public class CamaraIso : MonoBehaviour {

	public static CamaraIso I;

	public const int ALTO_PIXELES = 270;
	public const float PIXELES_POR_UNIDAD = 20f;
	public static float AspectoForzado;   //las capturas de las pruebas fijan 16:9

	public Camera cam;
	public Transform objetivo;
	public Vector2 foco;
	public float suavizado = 10f;
	public float adelanto = 0.18f;
	public bool pixelado = true;
	public Color fondo = new Color(0.08f, 0.07f, 0.1f);

	RenderTexture rt;
	RawImage pantalla;
	float temblor, tiempoTemblor;
	Vector2 desplazamiento;

	void Awake() {
		I = this;
		cam = GetComponent<Camera>();
		cam.orthographic = true;
		cam.orthographicSize = ALTO_PIXELES / 2f / PIXELES_POR_UNIDAD;
		cam.nearClipPlane = 0.1f;
		cam.farClipPlane = 120f;
		cam.clearFlags = CameraClearFlags.SolidColor;
		cam.backgroundColor = fondo;
		cam.transparencySortMode = TransparencySortMode.Orthographic;
		cam.allowMSAA = false;
		cam.allowHDR = false;
		transform.rotation = Quaternion.Euler(Iso.INCLINACION, Iso.GIRO, 0f);
		if (pixelado) PrepararPantalla();
	}

	void OnDestroy() {
		if (I == this) I = null;
		if (rt != null) {
			cam.targetTexture = null;
			rt.Release();
			Destroy(rt);
		}
	}

	void PrepararPantalla() {
		var lienzo = new GameObject("Pantalla pixelada", typeof(RectTransform));
		var c = lienzo.AddComponent<Canvas>();
		c.renderMode = RenderMode.ScreenSpaceOverlay;
		c.sortingOrder = -100;
		var img = new GameObject("Imagen", typeof(RectTransform));
		img.transform.SetParent(lienzo.transform, false);
		pantalla = img.AddComponent<RawImage>();
		pantalla.raycastTarget = false;
		var rtr = (RectTransform)img.transform;
		rtr.anchorMin = Vector2.zero;
		rtr.anchorMax = Vector2.one;
		rtr.offsetMin = rtr.offsetMax = Vector2.zero;
		AjustarTextura();
	}

	public void Fondo(Color c) {
		fondo = c;
		if (cam != null) cam.backgroundColor = c;
	}

	void AjustarTextura() {
		if (!pixelado) return;
		int alto = ALTO_PIXELES;
		float aspecto = AspectoForzado > 0f ? AspectoForzado : Screen.width / (float)Mathf.Max(1, Screen.height);
		int ancho = Mathf.Max(16, Mathf.RoundToInt(alto * aspecto));
		if (rt != null && rt.width == ancho && rt.height == alto) return;
		if (rt != null) {
			cam.targetTexture = null;
			rt.Release();
			Destroy(rt);
		}
		rt = new RenderTexture(ancho, alto, 24) { filterMode = FilterMode.Point, name = "Pixelado", antiAliasing = 1 };
		rt.Create();
		cam.targetTexture = rt;
		if (pantalla != null) pantalla.texture = rt;
	}

	public void Temblar(float fuerza, float duracion = 0.25f) {
		temblor = Mathf.Max(temblor, fuerza);
		tiempoTemblor = Mathf.Max(tiempoTemblor, duracion);
	}

	public void Fijar(Vector2 p) {
		foco = p;
		Colocar();
	}

	void LateUpdate() {
		AjustarTextura();
		float dt = Time.unscaledDeltaTime;
		if (objetivo != null) {
			var meta = Iso.V2(objetivo.position);
			var j = Jugador.I;
			if (j != null && j.transform == objetivo && !Entrada.Simulando) {
				var ap = Entrada.Apuntado;
				if (ap.HasValue) meta += Vector2.ClampMagnitude(ap.Value - meta, 6f) * adelanto;
			}
			if (Time.timeScale > 0f) foco = Vector2.Lerp(foco, meta, 1f - Mathf.Exp(-suavizado * dt));
		}
		if (tiempoTemblor > 0f && Time.timeScale > 0f) {
			tiempoTemblor -= dt;
			desplazamiento = Random.insideUnitCircle * temblor;
			if (tiempoTemblor <= 0f) { temblor = 0f; desplazamiento = Vector2.zero; }
		} else if (tiempoTemblor <= 0f) desplazamiento = Vector2.zero;
		Colocar();
	}

	void Colocar() {
		var punto = Iso.V3(foco + desplazamiento, 0f);
		var pos = punto - transform.forward * 50f;
		if (pixelado) {
			//ajustar a la rejilla de píxeles para que el escenario no "tiemble" al moverse
			float px = 1f / PIXELES_POR_UNIDAD;
			Vector3 r = transform.right, u = transform.up, f = transform.forward;
			float a = Mathf.Round(Vector3.Dot(pos, r) / px) * px;
			float b = Mathf.Round(Vector3.Dot(pos, u) / px) * px;
			float c = Vector3.Dot(pos, f);
			pos = r * a + u * b + f * c;
		}
		transform.position = pos;
	}

	//Punto del plano de disparo (altura 0.6) bajo una posición de la pantalla
	public Vector2? PuntoSuelo(Vector3 pantallaPos, float altura = 0.6f) {
		if (cam == null) return null;
		var vp = new Vector3(pantallaPos.x / Mathf.Max(1, Screen.width), pantallaPos.y / Mathf.Max(1, Screen.height), 0f);
		var rayo = cam.ViewportPointToRay(vp);
		if (Mathf.Abs(rayo.direction.y) < 0.0001f) return null;
		float t = (altura - rayo.origin.y) / rayo.direction.y;
		var p = rayo.origin + rayo.direction * t;
		return new Vector2(p.x, p.z);
	}

	//Posición en la pantalla (0..1) de un punto del mundo
	public Vector2 AVista(Vector3 mundo) => cam.WorldToViewportPoint(mundo);
}
