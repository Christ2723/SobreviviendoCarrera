using UnityEngine;

//Ataque en el suelo con aviso previo: primero se marca la zona (se va llenando) y luego golpea.
//Formas: círculo o rectángulo girado. Los jefes los usan para las llaves { }, el cronograma y la lista de tareas.
public class Peligro : MonoBehaviour {

	public enum Forma { Circulo, Rect }

	public Forma forma;
	public Vector2 centro;
	public float radio;
	public Vector2 medio;     //medio ancho y medio alto del rectángulo
	public float angulo;      //grados alrededor del eje vertical
	public float aviso, activo, dano;
	public Color color;
	public bool golpeo;
	public System.Action alActivar;
	float t;
	SpriteRenderer fondo, relleno, borde;

	public bool Activo => t >= aviso && t < aviso + activo;
	public float Progreso => aviso > 0f ? Mathf.Clamp01(t / aviso) : 1f;

	public static Peligro Circulo(Vector2 c, float r, float aviso, float activo, float dano, Color color) {
		var p = Nuevo(color, aviso, activo, dano);
		p.forma = Forma.Circulo;
		p.centro = c;
		p.radio = r;
		p.Preparar(Biblioteca.I.circulo, Biblioteca.I.anillo, new Vector2(r * 2f, r * 2f), 0f);
		return p;
	}

	public static Peligro Rect(Vector2 c, Vector2 medio, float anguloGrados, float aviso, float activo, float dano, Color color) {
		var p = Nuevo(color, aviso, activo, dano);
		p.forma = Forma.Rect;
		p.centro = c;
		p.medio = medio;
		p.angulo = anguloGrados;
		p.Preparar(Biblioteca.I.blanco, Biblioteca.I.marco, medio * 2f, anguloGrados);
		return p;
	}

	static Peligro Nuevo(Color color, float aviso, float activo, float dano) {
		var go = new GameObject("Peligro");
		go.transform.SetParent(Efectos.Contenedor, false);
		var p = go.AddComponent<Peligro>();
		p.color = color;
		p.aviso = aviso;
		p.activo = activo;
		p.dano = dano;
		return p;
	}

	SpriteRenderer Capa(string n, Sprite s, Vector2 tam, float y, int orden) {
		var go = new GameObject(n);
		go.transform.SetParent(transform, false);
		go.transform.localPosition = new Vector3(0f, y, 0f);
		go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
		var sr = go.AddComponent<SpriteRenderer>();
		sr.sprite = s;
		sr.sharedMaterial = Biblioteca.I.matTransparente;
		sr.sortingOrder = orden;
		if (s != null) {
			var tamSprite = s.bounds.size;
			go.transform.localScale = new Vector3(tam.x / Mathf.Max(0.01f, tamSprite.x), tam.y / Mathf.Max(0.01f, tamSprite.y), 1f);
		}
		return sr;
	}

	void Preparar(Sprite relleno_, Sprite borde_, Vector2 tam, float ang) {
		transform.position = Iso.V3(centro);
		transform.rotation = Quaternion.Euler(0f, ang, 0f);
		fondo = Capa("Fondo", relleno_, tam, 0.02f, -5);
		relleno = Capa("Relleno", relleno_, tam, 0.025f, -4);
		borde = Capa("Borde", borde_, tam, 0.03f, -3);
		Pintar();
	}

	void Pintar() {
		float p = Progreso;
		float pulso = 0.5f + 0.5f * Mathf.Sin(t * 18f);
		if (t < aviso) {
			fondo.color = new Color(color.r, color.g, color.b, 0.16f + 0.06f * pulso);
			relleno.color = new Color(color.r, color.g, color.b, 0.32f);
			relleno.transform.localScale = new Vector3(
				forma == Forma.Circulo ? fondo.transform.localScale.x * p : fondo.transform.localScale.x,
				fondo.transform.localScale.y * p, 1f);
			borde.color = new Color(color.r, color.g, color.b, 0.55f + 0.35f * pulso);
		} else if (t < aviso + activo) {
			var claro = Color.Lerp(color, Color.white, 0.55f);
			fondo.color = new Color(claro.r, claro.g, claro.b, 0.75f);
			relleno.color = new Color(claro.r, claro.g, claro.b, 0f);
			borde.color = new Color(1f, 1f, 1f, 0.95f);
		} else {
			float f = 1f - Mathf.Clamp01((t - aviso - activo) / 0.25f);
			fondo.color = new Color(color.r, color.g, color.b, 0.5f * f);
			relleno.color = Color.clear;
			borde.color = new Color(color.r, color.g, color.b, 0.5f * f);
		}
	}

	public bool Dentro(Vector2 p, float margen = 0f) {
		if (forma == Forma.Circulo) return (p - centro).sqrMagnitude <= (radio + margen) * (radio + margen);
		//el giro "angulo" alrededor de Y lleva el eje x local a (cos, -sin) en el plano (x, z)
		float a = angulo * Mathf.Deg2Rad;
		var ex = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
		var ez = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
		var d = p - centro;
		return Mathf.Abs(Vector2.Dot(d, ex)) <= medio.x + margen && Mathf.Abs(Vector2.Dot(d, ez)) <= medio.y + margen;
	}

	void Update() {
		float dt = Time.deltaTime;
		if (dt <= 0f) return;
		bool antes = t >= aviso;
		t += dt;
		if (!antes && t >= aviso) {
			alActivar?.Invoke();
			if (dano > 0f) Sonido.Efecto(Sonido.I?.sExplosion, 0.35f, 0.1f);
		}
		if (Activo && !golpeo && dano > 0f) {
			var j = Jugador.I;
			if (j != null && j.PuedeRecibir && Dentro(j.pos, Jugador.RADIO * 0.6f)) {
				golpeo = true;
				j.Danar(dano, centro);
			}
		}
		if (t > aviso + activo + 0.25f) { Destroy(gameObject); return; }
		Pintar();
	}
}

//Onda circular que se expande desde un punto, con un hueco por donde se puede pasar (antena de Gioberty)
public class Onda : MonoBehaviour {
	public Vector2 centro;
	public float velocidad = 5f, radioMax = 14f, grosor = 0.45f, dano;
	public float huecoInicio, huecoAncho;   //grados
	public Color color = new Color(0.3f, 0.7f, 1f);
	float radio = 0.3f;
	bool golpeo;
	LineRenderer lr;

	public static Onda Crear(Vector2 c, float vel, float dano, float huecoInicio, float huecoAncho, Color color) {
		var go = new GameObject("Onda");
		go.transform.SetParent(Efectos.Contenedor, false);
		var o = go.AddComponent<Onda>();
		o.centro = c;
		o.velocidad = vel;
		o.dano = dano;
		o.huecoInicio = huecoInicio;
		o.huecoAncho = huecoAncho;
		o.color = color;
		o.lr = go.AddComponent<LineRenderer>();
		o.lr.sharedMaterial = Biblioteca.I.matLinea;
		o.lr.useWorldSpace = true;
		o.lr.widthMultiplier = 0.32f;
		o.lr.numCapVertices = 0;
		o.lr.alignment = LineAlignment.View;
		o.lr.startColor = o.lr.endColor = color;
		o.lr.positionCount = 0;
		return o;
	}

	bool EnHueco(float gradosDireccion) {
		float d = Mathf.DeltaAngle(huecoInicio + huecoAncho * 0.5f, gradosDireccion);
		return Mathf.Abs(d) <= huecoAncho * 0.5f;
	}

	void Update() {
		float dt = Time.deltaTime;
		if (dt <= 0f) return;
		radio += velocidad * dt;
		if (radio > radioMax) { Destroy(gameObject); return; }
		var j = Jugador.I;
		if (!golpeo && j != null && j.PuedeRecibir) {
			var d = j.pos - centro;
			float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
			if (Mathf.Abs(d.magnitude - radio) < grosor && !EnHueco(ang)) {
				golpeo = true;
				j.Danar(dano, centro);
			}
		}
		//dibujo del arco (sin el hueco)
		int n = Mathf.Clamp(Mathf.CeilToInt(radio * 10f), 16, 120);
		var puntos = new System.Collections.Generic.List<Vector3>();
		float inicio = huecoInicio + huecoAncho, total = 360f - huecoAncho;
		for (int i = 0; i <= n; i++) {
			float a = (inicio + total * i / n) * Mathf.Deg2Rad;
			puntos.Add(Iso.V3(centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radio, 0.15f));
		}
		lr.positionCount = puntos.Count;
		lr.SetPositions(puntos.ToArray());
		float alfa = Mathf.Clamp01((radioMax - radio) / 2f);
		var c = new Color(color.r, color.g, color.b, alfa);
		lr.startColor = lr.endColor = c;
	}
}

//Línea dibujada en el suelo (rutas de paquetes, ramas del árbol de nodos)
public static class Lineas {
	public static LineRenderer Crear(Transform padre, Vector2[] puntos, Color color, float ancho, float altura = 0.04f) {
		var go = new GameObject("Linea");
		go.transform.SetParent(padre != null ? padre : Efectos.Contenedor, false);
		var lr = go.AddComponent<LineRenderer>();
		lr.sharedMaterial = Biblioteca.I.matLinea;
		lr.useWorldSpace = true;
		lr.widthMultiplier = ancho;
		lr.alignment = LineAlignment.TransformZ;
		go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
		lr.positionCount = puntos.Length;
		for (int i = 0; i < puntos.Length; i++) lr.SetPosition(i, Iso.V3(puntos[i], altura));
		lr.startColor = lr.endColor = color;
		lr.numCornerVertices = 2;
		return lr;
	}
}
