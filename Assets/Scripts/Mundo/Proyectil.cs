using System.Collections.Generic;
using UnityEngine;

//Proyectiles del jugador y de los enemigos. Se mueven sobre el plano a 0.6 de altura.
//Pueden seguir una ruta de puntos (paquetes de red) o volar en línea recta.
public class Proyectil : MonoBehaviour {

	public static readonly List<Proyectil> Activos = new List<Proyectil>();

	public Vector2 pos, vel;
	public float radio = 0.2f;
	public float dano;
	public float vida = 4f;
	public bool delJugador;
	public bool atraviesaParedes;
	public bool critico;
	public float giro;              //grados por segundo (libros, llaves)
	public float altura = 0.6f;
	public List<Vector2> ruta;      //si existe, la sigue a "rapidez"
	public float rapidez;
	public System.Action<Proyectil> alMorir;
	int tramo;
	float angulo;
	SpriteRenderer sr;
	bool orientar = true;

	public static Proyectil Crear(Vector2 pos, Vector2 vel, float dano, float radio, Sprite s, bool delJugador, Color? color = null,
		float vida = 4f, float escala = 1f, bool orientar = true) {
		var b = Biblioteca.I;
		var go = new GameObject(delJugador ? "BalaJugador" : "BalaEnemiga");
		go.transform.SetParent(Efectos.Contenedor, false);
		var p = go.AddComponent<Proyectil>();
		p.pos = pos;
		p.vel = vel;
		p.dano = dano;
		p.radio = radio;
		p.delJugador = delJugador;
		p.vida = vida;
		p.orientar = orientar;
		p.sr = go.AddComponent<SpriteRenderer>();
		p.sr.sprite = s;
		p.sr.sharedMaterial = b.matSprite;
		if (color.HasValue) p.sr.color = color.Value;
		go.transform.localScale = Vector3.one * escala;
		p.Colocar();
		Activos.Add(p);
		return p;
	}

	void OnDestroy() => Activos.Remove(this);

	public SpriteRenderer Render => sr;

	void Colocar() {
		transform.position = Iso.V3(pos, altura);
		if (orientar && vel.sqrMagnitude > 0.0001f) {
			var s = Iso.APantalla(vel);
			angulo = Mathf.Atan2(s.y * 0.5f, s.x) * Mathf.Rad2Deg;
		}
		angulo += giro * Time.deltaTime;
		transform.rotation = Quaternion.Euler(Iso.INCLINACION, Iso.GIRO, 0f) * Quaternion.Euler(0f, 0f, angulo);
	}

	void Update() {
		float dt = Time.deltaTime;
		if (dt <= 0f) return;
		vida -= dt;
		if (vida <= 0f) { Morir(false); return; }

		if (ruta != null && tramo < ruta.Count) {
			float avance = rapidez * dt;
			while (avance > 0f && tramo < ruta.Count) {
				var d = ruta[tramo] - pos;
				if (d.magnitude <= avance) { pos = ruta[tramo]; avance -= d.magnitude; tramo++; }
				else { vel = d.normalized * rapidez; pos += d.normalized * avance; avance = 0f; }
			}
			if (tramo >= ruta.Count) { Morir(false); return; }
		} else {
			pos += vel * dt;
		}

		var m = Mundo.Mapa;
		if (!atraviesaParedes && m != null) {
			var k = Mapa.CeldaDe(pos);
			if (m.BloqueaBala(k.x, k.y)) { Morir(true); return; }
		}

		if (delJugador) {
			for (int i = Objetivos.Lista.Count - 1; i >= 0; i--) {
				var o = Objetivos.Lista[i];
				if (!o.Golpeable) continue;
				if ((o.Pos - pos).sqrMagnitude <= (o.Radio + radio) * (o.Radio + radio)) {
					o.Golpear(dano, vel.normalized, critico);
					Morir(true);
					return;
				}
			}
		} else {
			var j = Jugador.I;
			if (j != null && j.PuedeRecibir && (j.pos - pos).sqrMagnitude <= (Jugador.RADIO + radio) * (Jugador.RADIO + radio)) {
				j.Danar(dano, pos);
				Morir(true);
				return;
			}
		}
		Colocar();
	}

	public void Morir(bool impacto) {
		if (impacto && sr != null) Efectos.Particulas(pos, sr.color.a > 0f && sr.color != Color.white ? sr.color : new Color(1f, 0.9f, 0.6f), 4, 2.5f, altura, 0.25f, 0.6f);
		alMorir?.Invoke(this);
		Destroy(gameObject);
	}

	//Borra todas las balas enemigas (al morir un jefe o al cambiar de sala)
	public static void LimpiarEnemigas() {
		for (int i = Activos.Count - 1; i >= 0; i--) if (!Activos[i].delJugador) Destroy(Activos[i].gameObject);
	}
}
