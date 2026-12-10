using UnityEngine;
using UnityEngine.UI;

//Texto de interfaz dibujado con la fuente de pixel art. Admite colores con <#rrggbb>texto</>.
[RequireComponent(typeof(CanvasRenderer))]
public class TextoPixel : MaskableGraphic {

	[TextArea(2, 6)]
	[SerializeField] string texto = "";
	public int escala = 3;
	public TextAnchor alineacion = TextAnchor.MiddleCenter;
	public bool ajustar = true;
	public bool sombra = true;
	public Color colorSombra = new Color(0f, 0f, 0f, 0.75f);
	public int interlineado = 3;

	public string text {
		get => texto;
		set {
			if (texto == value) return;
			texto = value ?? "";
			SetVerticesDirty();
		}
	}

	public override Texture mainTexture => FuentePixel.Textura;

	//Alto total en unidades de lienzo del texto actual
	public float AltoTexto {
		get {
			var lineas = FuentePixel.Lineas(FuentePixel.Analizar(texto, color), ajustar ? Mathf.FloorToInt(rectTransform.rect.width / escala) : 0);
			return (lineas.Count * (FuentePixel.ALTO + interlineado) - interlineado) * escala;
		}
	}

	protected override void OnPopulateMesh(VertexHelper vh) {
		vh.Clear();
		if (string.IsNullOrEmpty(texto)) return;
		var r = rectTransform.rect;
		int s = Mathf.Max(1, escala);
		var cars = FuentePixel.Analizar(texto, color);
		var lineas = FuentePixel.Lineas(cars, ajustar ? Mathf.FloorToInt(r.width / s) : 0);
		float altoLinea = (FuentePixel.ALTO + interlineado) * s;
		float altoTotal = lineas.Count * altoLinea - interlineado * s;

		int vertical = (int)alineacion / 3;   //0 arriba, 1 centro, 2 abajo
		int horizontal = (int)alineacion % 3; //0 izquierda, 1 centro, 2 derecha
		float yInicio = vertical == 0 ? r.yMax : vertical == 1 ? r.center.y + altoTotal * 0.5f : r.yMin + altoTotal;
		yInicio = Mathf.Round(yInicio);

		for (int pasada = sombra ? 0 : 1; pasada < 2; pasada++) {
			float y = yInicio;
			foreach (var linea in lineas) {
				float ancho = FuentePixel.AnchoLinea(linea) * s;
				float x = horizontal == 0 ? r.xMin : horizontal == 1 ? r.center.x - ancho * 0.5f : r.xMax - ancho;
				x = Mathf.Round(x);
				foreach (var car in linea) {
					if (car.c != ' ') {
						var g = FuentePixel.De(car.c);
						float w = g.ancho * s;
						float h = FuentePixel.ALTO * s;
						float dx = pasada == 0 ? s : 0f, dy = pasada == 0 ? -s : 0f;
						Color col = pasada == 0 ? new Color(colorSombra.r, colorSombra.g, colorSombra.b, colorSombra.a * car.color.a) : car.color;
						Quad(vh, new Vector2(x + dx, y - h + dy), new Vector2(x + w + dx, y + dy), g.uv, col);
					}
					x += (FuentePixel.AnchoCaracter(car.c) + FuentePixel.ESPACIADO) * s;
				}
				y -= altoLinea;
			}
		}
	}

	static void Quad(VertexHelper vh, Vector2 min, Vector2 max, Rect uv, Color32 c) {
		int i = vh.currentVertCount;
		vh.AddVert(new Vector3(min.x, min.y), c, new Vector2(uv.xMin, uv.yMin));
		vh.AddVert(new Vector3(min.x, max.y), c, new Vector2(uv.xMin, uv.yMax));
		vh.AddVert(new Vector3(max.x, max.y), c, new Vector2(uv.xMax, uv.yMax));
		vh.AddVert(new Vector3(max.x, min.y), c, new Vector2(uv.xMax, uv.yMin));
		vh.AddTriangle(i, i + 1, i + 2);
		vh.AddTriangle(i + 2, i + 3, i);
	}

#if UNITY_EDITOR
	protected override void OnValidate() {
		base.OnValidate();
		SetVerticesDirty();
	}
#endif
}
