using UnityEngine;

//Efectos visuales pequeños: partículas, números de daño, estelas, monedas y café.
public static class Efectos {

	static Transform contenedor;

	public static Transform Contenedor {
		get {
			if (contenedor == null) contenedor = new GameObject("Efectos").transform;
			return contenedor;
		}
	}

	public static void Particulas(Vector2 pos, Color color, int n, float velocidad = 4f, float altura = 0.6f, float vida = 0.45f, float tam = 1f) {
		var b = Biblioteca.I;
		for (int i = 0; i < n; i++) {
			var go = new GameObject("Particula");
			go.transform.SetParent(Contenedor, false);
			go.transform.position = Iso.V3(pos, altura);
			go.transform.rotation = Quaternion.Euler(Iso.INCLINACION, Iso.GIRO, 0f);
			go.transform.localScale = Vector3.one * tam * Random.Range(0.7f, 1.3f);
			var sr = go.AddComponent<SpriteRenderer>();
			sr.sprite = b.chispa;
			sr.sharedMaterial = b.matTransparente;
			sr.color = color;
			var p = go.AddComponent<Particula>();
			var dir = Random.insideUnitCircle.normalized;
			p.vel = new Vector3(dir.x, Random.Range(0.4f, 1.4f), dir.y) * velocidad * Random.Range(0.5f, 1f);
			p.vida = p.total = vida * Random.Range(0.7f, 1.2f);
			p.sr = sr;
		}
	}

	public static void Numero(Vector2 pos, float valor, Color color, bool grande = false) {
		string t = Mathf.Max(1, Mathf.RoundToInt(valor)).ToString();
		Texto(pos, grande ? t + "!" : t, color, 1.5f);
	}

	public static TextoMundo Texto(Vector2 pos, string t, Color color, float altura = 1.6f, float duracion = 0.8f) {
		var tm = TextoMundo.Crear(Contenedor, t, color);
		tm.transform.position = Iso.V3(pos + Random.insideUnitCircle * 0.2f, altura);
		var f = tm.gameObject.AddComponent<Flotante>();
		f.vida = f.total = duracion;
		f.tm = tm;
		return tm;
	}

	//Copia del sprite que se desvanece (estela de la esquiva)
	public static void Estela(SpriteRenderer origen, Color color) {
		var go = new GameObject("Estela");
		go.transform.SetParent(Contenedor, false);
		go.transform.position = origen.transform.position;
		go.transform.rotation = origen.transform.rotation;
		go.transform.localScale = origen.transform.lossyScale;
		var sr = go.AddComponent<SpriteRenderer>();
		sr.sprite = origen.sprite;
		sr.flipX = origen.flipX;
		sr.sharedMaterial = Biblioteca.I.matTransparente;
		sr.color = color;
		var p = go.AddComponent<Particula>();
		p.vel = Vector3.zero;
		p.vida = p.total = 0.25f;
		p.sr = sr;
		p.gravedad = 0f;
	}

	//iman = 0: las monedas vuelan hacia el jugador desde cualquier distancia (botín de enemigos y jefes);
	//iman > 0: esperan en el suelo hasta que el jugador se acerque a esa distancia (premio de la cafetería)
	public static void Monedas(Vector2 pos, int total, float iman = 0f) {
		int piezas = Mathf.Clamp(total, 1, 12);
		int resto = total;
		for (int i = 0; i < piezas; i++) {
			int valor = i == piezas - 1 ? resto : Mathf.Max(1, total / piezas);
			resto -= valor;
			Recogible.Crear(Recogible.Tipo.Moneda, pos, valor).iman = iman;
		}
	}
}

public class Particula : MonoBehaviour {
	public Vector3 vel;
	public float vida, total;
	public float gravedad = 9f;
	public SpriteRenderer sr;

	void Update() {
		float dt = Time.deltaTime;
		vida -= dt;
		if (vida <= 0f) { Destroy(gameObject); return; }
		vel.y -= gravedad * dt;
		var p = transform.position + vel * dt;
		if (p.y < 0.05f && gravedad > 0f) { p.y = 0.05f; vel *= 0.5f; vel.y = Mathf.Abs(vel.y) * 0.3f; }
		transform.position = p;
		var c = sr.color;
		c.a = Mathf.Clamp01(vida / total) * (total > 0.3f ? 1f : 0.6f);
		sr.color = c;
	}
}

public class Flotante : MonoBehaviour {
	public float vida, total;
	public TextoMundo tm;

	void Update() {
		vida -= Time.deltaTime;
		if (vida <= 0f) { Destroy(gameObject); return; }
		transform.position += Vector3.up * Time.deltaTime * 1.2f;
		if (vida < total * 0.4f) {
			var c = tm.Color;
			c.a = vida / (total * 0.4f);
			tm.Color = c;
		}
	}
}

//Monedas y café que el jugador recoge al pasar cerca (las monedas vuelan hacia él según su imán)
public class Recogible : MonoBehaviour {
	public enum Tipo { Moneda, Cafe }
	public Tipo tipo;
	public int valor;
	public float iman;
	Vector2 pos, vel;
	float t, altura;
	SpriteRenderer sr;

	public static Recogible Crear(Tipo tipo, Vector2 pos, int valor) {
		var b = Biblioteca.I;
		var go = new GameObject(tipo.ToString());
		go.transform.SetParent(Efectos.Contenedor, false);
		var r = go.AddComponent<Recogible>();
		r.tipo = tipo;
		r.valor = valor;
		r.pos = pos;
		r.vel = tipo == Tipo.Moneda ? Random.insideUnitCircle.normalized * Random.Range(1.5f, 4f) : Vector2.zero;
		var vis = new GameObject("Sprite");
		vis.transform.SetParent(go.transform, false);
		Iso.DePie(vis.transform);
		r.sr = vis.AddComponent<SpriteRenderer>();
		r.sr.sprite = tipo == Tipo.Moneda ? b.moneda[0] : b.cafe;
		r.sr.sharedMaterial = b.matSprite;
		go.transform.position = Iso.V3(pos);
		return r;
	}

	void Update() {
		float dt = Time.deltaTime;
		t += dt;
		var j = Jugador.I;
		if (tipo == Tipo.Moneda) {
			var d = j != null ? j.pos - pos : Vector2.zero;
			if (t > 0.4f && j != null && !j.Muerto && (iman <= 0f || d.magnitude < iman)) {
				vel = Vector2.MoveTowards(vel, d.normalized * 13f, 40f * dt);
				if (d.magnitude < 0.45f) { Recoger(); return; }
			} else vel *= Mathf.Exp(-3f * dt);
			pos += vel * dt;
			if (Mundo.Mapa != null && t <= 0.4f) {
				var k = Mapa.CeldaDe(pos);
				if (Mundo.Mapa.Bloquea(k.x, k.y)) { pos -= vel * dt; vel = -vel * 0.4f; }
			}
			altura = Mathf.Abs(Mathf.Sin(t * 9f)) * Mathf.Max(0f, 0.4f - t);
			var b = Biblioteca.I;
			sr.sprite = b.moneda[Mathf.FloorToInt(t * 10f) % b.moneda.Length];
			if (t > 25f && iman <= 0f) Destroy(gameObject);
		} else {
			altura = 0.1f + Mathf.Sin(t * 3f) * 0.08f;
			if (j != null && !j.Muerto && (j.pos - pos).magnitude < 0.7f) { Recoger(); return; }
		}
		transform.position = Iso.V3(pos, altura);
	}

	void Recoger() {
		if (tipo == Tipo.Moneda) {
			Partida.GanarMonedas(valor);
			Sonido.Efecto(Sonido.I?.sMoneda, 0.5f, 0.12f);
		} else {
			Jugador.I.Curar(Jugador.I.est.vidaMax * 0.35f);
			Sonido.Efecto(Sonido.I?.sCurar, 0.8f);
		}
		Destroy(gameObject);
	}
}
