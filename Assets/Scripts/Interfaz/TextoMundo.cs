using UnityEngine;

//Texto de pixel art dentro del mundo (globos de los profesores, números de daño, letreros).
//1 píxel de la fuente = 1/20 de unidad, igual que los sprites.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TextoMundo : MonoBehaviour {

	public const float PIXEL = 1f / 20f;

	string texto = "";
	Color color = Color.white;
	bool encima;
	int anchoMax;
	Mesh malla;
	MeshRenderer mr;
	public bool fondo;
	public Color colorFondo = new Color(0.05f, 0.05f, 0.1f, 0.85f);

	public static TextoMundo Crear(Transform padre, string t, Color c, int escala = 1, bool siempreEncima = true) {
		var go = new GameObject("Texto");
		if (padre != null) go.transform.SetParent(padre, false);
		Iso.DePie(go.transform, escala);
		var tm = go.AddComponent<TextoMundo>();
		tm.encima = siempreEncima;
		tm.color = c;
		tm.texto = t;
		tm.Reconstruir();
		return tm;
	}

	public string Texto {
		get => texto;
		set { if (value != texto) { texto = value ?? ""; Reconstruir(); } }
	}

	public Color Color {
		get => color;
		set { color = value; Reconstruir(); }
	}

	public void Ajustar(int anchoPixeles) {
		anchoMax = anchoPixeles;
		Reconstruir();
	}

	void Reconstruir() {
		if (mr == null) {
			mr = GetComponent<MeshRenderer>();
			var b = Biblioteca.I;
			var mat = new Material(encima ? b.matEncima : b.matTransparente) { mainTexture = FuentePixel.Textura };
			if (encima) mat.renderQueue = 3500;
			mr.sharedMaterial = mat;
			mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			malla = new Mesh { name = "Texto" };
			GetComponent<MeshFilter>().sharedMesh = malla;
		}
		var m = new Malla();
		var lineas = FuentePixel.Lineas(FuentePixel.Analizar(texto, color), anchoMax);
		int altoLinea = FuentePixel.ALTO + 2;
		float altoTotal = lineas.Count * altoLinea;
		int anchoMayor = 0;
		foreach (var l in lineas) anchoMayor = Mathf.Max(anchoMayor, FuentePixel.AnchoLinea(l));
		var uvBlanco = FuentePixel.De('■').uv;
		uvBlanco = new Rect(uvBlanco.x + uvBlanco.width * 0.5f, uvBlanco.y + uvBlanco.height * 0.5f, 0.0001f, 0.0001f);
		if (fondo && texto.Length > 0) {
			float fx = (anchoMayor * 0.5f + 3) * PIXEL, fy0 = -3 * PIXEL, fy1 = (altoTotal + 1) * PIXEL;
			m.Quad(new Vector3(-fx, fy0, 0.01f), new Vector3(-fx, fy1, 0.01f), new Vector3(fx, fy1, 0.01f), new Vector3(fx, fy0, 0.01f), uvBlanco, colorFondo);
		}
		float y = altoTotal - altoLinea;
		foreach (var linea in lineas) {
			float x = -FuentePixel.AnchoLinea(linea) * 0.5f;
			foreach (var car in linea) {
				if (car.c != ' ') {
					var g = FuentePixel.De(car.c);
					for (int pasada = 0; pasada < 2; pasada++) {
						float dx = pasada == 0 ? 1 : 0, dy = pasada == 0 ? -1 : 0;
						Color col = pasada == 0 ? new Color(0f, 0f, 0f, 0.8f * car.color.a) : car.color;
						float z = pasada == 0 ? 0.005f : 0f;
						var a = new Vector3((x + dx) * PIXEL, (y + dy) * PIXEL, z);
						var c = new Vector3((x + dx + g.ancho) * PIXEL, (y + dy + FuentePixel.ALTO) * PIXEL, z);
						m.Quad(a, new Vector3(a.x, c.y, z), c, new Vector3(c.x, a.y, z), g.uv, col);
					}
				}
				x += FuentePixel.AnchoCaracter(car.c) + FuentePixel.ESPACIADO;
			}
			y -= altoLinea;
		}
		var nueva = m.Crear("Texto");
		malla.Clear();
		malla.SetVertices(new System.Collections.Generic.List<Vector3>(nueva.vertices));
		malla.SetUVs(0, new System.Collections.Generic.List<Vector2>(nueva.uv));
		malla.SetColors(new System.Collections.Generic.List<Color32>(nueva.colors32));
		malla.SetTriangles(nueva.triangles, 0);
		malla.RecalculateBounds();
		Destroy(nueva);
	}

	new static void Destroy(Object o) {
		if (Application.isPlaying) Object.Destroy(o);
		else Object.DestroyImmediate(o);
	}

	void OnDestroy() {
		if (malla != null) Destroy(malla);
		if (mr != null && mr.sharedMaterial != null) Destroy(mr.sharedMaterial);
	}
}
