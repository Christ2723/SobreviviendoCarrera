using UnityEngine;

//Enemigos comunes inspirados en errores de programación, virus y equipos dañados.
//  Bicho (bug): persigue y muerde.            Virus: persigue y embiste tras una línea de aviso.
//  Monitor dañado: ráfagas de chispas.        Impresora atascada: abanico de hojas.
//  Ventana de error: anillo de balas y se teletransporta.
public class Enemigo : MonoBehaviour, IObjetivo {

	public static int Vivos;

	public TipoEnemigo tipo;
	public Vector2 pos;
	public float vida, vidaMax, dano, velocidad, radio;
	public Sala sala;
	DefEnemigo def;
	float dificultad;
	Cuerpo cuerpo;
	SpritesEnemigo spr;
	Vector2 empuje, dirEmbestida, objetivoRumbo;
	float animT, temporizador, enfriaContacto, aviso, embestida, recuperacion, invisibilidad;
	int rafaga;
	bool muerto;
	LineRenderer lineaAviso;
	Color colorBala;

	public Vector2 Pos => pos;
	public float Radio => radio;
	public bool Golpeable => !muerto && invisibilidad <= 0f;

	public static Enemigo Crear(TipoEnemigo tipo, Vector2 pos, float dificultad, Sala sala) {
		var go = new GameObject("Enemigo " + tipo);
		var e = go.AddComponent<Enemigo>();
		e.tipo = tipo;
		e.def = Enemigos.Todos[(int)tipo];
		e.dificultad = dificultad;
		e.vida = e.vidaMax = e.def.vida * dificultad;
		e.dano = e.def.dano * (1f + (dificultad - 1f) * 0.6f);
		e.velocidad = e.def.velocidad * (1f + (dificultad - 1f) * 0.2f);
		e.radio = e.def.radio;
		e.pos = pos;
		e.sala = sala;
		e.spr = Biblioteca.I.enemigos[(int)tipo];
		e.cuerpo = Cuerpo.Crear(go.transform, e.spr.mover[0], e.radio * 2.2f);
		e.temporizador = Random.Range(0.8f, 1.8f);
		e.animT = Random.value;
		e.colorBala = tipo == TipoEnemigo.Monitor ? new Color(0.5f, 0.9f, 1f) : tipo == TipoEnemigo.Ventana ? new Color(1f, 0.35f, 0.35f) : Color.white;
		go.transform.position = Iso.V3(pos);
		Objetivos.Lista.Add(e);
		Vivos++;
		return e;
	}

	void OnDestroy() {
		Objetivos.Lista.Remove(this);
		if (!muerto) Vivos--;
	}

	float Cadencia => 1f / (1f + (dificultad - 1f) * 0.35f);

	void Update() {
		float dt = Time.deltaTime;
		if (dt <= 0f || muerto) return;
		animT += dt;
		enfriaContacto -= dt;
		var j = Jugador.I;
		var m = Mundo.Mapa;
		if (j == null || m == null) return;
		var aJugador = j.pos - pos;
		float distancia = aJugador.magnitude;
		var dir = distancia > 0.01f ? aJugador / distancia : Vector2.zero;
		Vector2 mov = Vector2.zero;
		bool avisando = aviso > 0f;
		bool activo = !j.Muerto;

		switch (tipo) {
			case TipoEnemigo.Bicho:
				if (activo) mov = Rumbo(j.pos, m) * velocidad;
				break;

			case TipoEnemigo.Virus:
				if (embestida > 0f) {
					embestida -= dt;
					mov = dirEmbestida * velocidad * 4.2f;
					if (embestida <= 0f) recuperacion = 0.7f;
				} else if (aviso > 0f) {
					aviso -= dt;
					MostrarLinea(pos, pos + dirEmbestida * 4.6f, new Color(1f, 0.2f, 0.2f, 0.5f + 0.4f * Mathf.Sin(animT * 30f)));
					if (aviso <= 0f) { embestida = 0.32f; OcultarLinea(); Sonido.Efecto(Sonido.I?.sEsquiva, 0.4f, 0.2f); }
				} else if (recuperacion > 0f) {
					recuperacion -= dt;
				} else if (activo) {
					mov = Rumbo(j.pos, m) * velocidad;
					temporizador -= dt;
					if (distancia < 4.5f && temporizador <= 0f && m.Visible(pos, j.pos)) {
						dirEmbestida = dir;
						aviso = 0.6f;
						temporizador = 2.4f * Cadencia;
					}
				}
				break;

			case TipoEnemigo.Monitor:
			case TipoEnemigo.Impresora: {
				float lejos = tipo == TipoEnemigo.Monitor ? 6.5f : 6f, cerca = 3.5f;
				if (activo && aviso <= 0f && rafaga <= 0) {
					if (distancia > lejos || !m.Visible(pos, j.pos)) mov = Rumbo(j.pos, m) * velocidad;
					else if (distancia < cerca) mov = -dir * velocidad;
					else mov = new Vector2(-dir.y, dir.x) * velocidad * 0.5f * Mathf.Sign(Mathf.Sin(animT * 0.7f + pos.x));
				}
				temporizador -= dt;
				if (activo && aviso <= 0f && rafaga <= 0 && temporizador <= 0f && distancia < 10f && m.Visible(pos, j.pos)) {
					aviso = tipo == TipoEnemigo.Monitor ? 0.45f : 0.6f;
					cuerpo.Destellar(0.8f, new Color(1f, 0.3f, 0.2f));
				}
				if (aviso > 0f) {
					aviso -= dt;
					if (aviso <= 0f) {
						if (tipo == TipoEnemigo.Monitor) { rafaga = 3; temporizador = 0f; }
						else {
							for (int i = -2; i <= 2; i++) Disparar(Rotar(dir, i * 13f), 6f, Biblioteca.I.hoja, Color.white, 0.25f);
							temporizador = 3.2f * Cadencia;
						}
					}
				}
				if (rafaga > 0) {
					temporizador -= dt;
					if (temporizador <= 0f) {
						Disparar(dir, 7.5f, Biblioteca.I.balaRoja, colorBala, 0.2f);
						rafaga--;
						temporizador = rafaga > 0 ? 0.16f : 2.4f * Cadencia;
					}
				}
				break;
			}

			case TipoEnemigo.Ventana:
				if (invisibilidad > 0f) {
					invisibilidad -= dt;
					cuerpo.Tinte = new Color(1f, 1f, 1f, 0f);
					cuerpo.sr.enabled = false;
					if (invisibilidad <= 0f) {
						cuerpo.sr.enabled = true;
						cuerpo.Tinte = Color.white;
						Efectos.Particulas(pos, new Color(1f, 0.4f, 0.4f), 6, 2f);
					}
					break;
				}
				if (activo && aviso <= 0f) mov = new Vector2(-dir.y, dir.x) * velocidad * 0.6f + (distancia > 6f ? dir * velocidad : Vector2.zero);
				temporizador -= dt;
				if (activo && aviso <= 0f && temporizador <= 0f && distancia < 11f) {
					aviso = 0.55f;
					cuerpo.Destellar(1f, new Color(1f, 0.25f, 0.25f));
				}
				if (aviso > 0f) {
					aviso -= dt;
					if (aviso <= 0f) {
						int n = 8;
						float desfase = Random.Range(0f, 45f);
						for (int i = 0; i < n; i++) Disparar(Rotar(Vector2.right, desfase + i * 360f / n), 4.6f, Biblioteca.I.balaRoja, colorBala, 0.2f);
						temporizador = 3.4f * Cadencia;
						Teletransportar(m, j.pos);
					}
				}
				break;
		}

		//Separación entre enemigos para que no se amontonen
		foreach (var o in Objetivos.Lista) {
			if (o == (IObjetivo)this || !(o is Enemigo otro)) continue;
			var d = pos - otro.pos;
			float minimo = radio + otro.radio;
			if (d.sqrMagnitude < minimo * minimo && d.sqrMagnitude > 0.0001f) mov += d.normalized * 2.5f;
		}

		pos = m.Mover(pos, (mov + empuje) * dt, radio * 0.85f);
		empuje = Vector2.MoveTowards(empuje, Vector2.zero, 25f * dt);

		//Daño por contacto
		if (activo && enfriaContacto <= 0f && distancia < radio + Jugador.RADIO + 0.05f && j.PuedeRecibir) {
			float d = tipo == TipoEnemigo.Bicho || tipo == TipoEnemigo.Virus ? dano : dano * 0.6f;
			if (embestida > 0f) d *= 1.3f;
			j.Danar(d, pos);
			enfriaContacto = 0.8f;
		}

		transform.position = Iso.V3(pos, tipo == TipoEnemigo.Ventana ? 0.25f + Mathf.Sin(animT * 3f) * 0.08f : 0f);
		bool voltear = Iso.APantalla(dir).x < 0f;
		cuerpo.Mostrar(avisando && spr.aviso != null ? spr.aviso : Cuerpo.Cuadro(spr.mover, animT, tipo == TipoEnemigo.Bicho ? 10f : 5f), voltear);
	}

	//Hacia dónde caminar: directo si hay línea de visión, si no, por el campo de distancias de la sala
	Vector2 Rumbo(Vector2 destino, Mapa m) {
		if ((destino - pos).sqrMagnitude < 0.01f) return Vector2.zero;
		if (m.Visible(pos, destino)) return (destino - pos).normalized;
		var nivel = Nivel.I;
		if (nivel == null) return (destino - pos).normalized;
		var sig = m.Siguiente(Mapa.CeldaDe(pos), nivel.Flujo);
		var meta = Mapa.CentroDe(sig);
		var d = meta - pos;
		return d.sqrMagnitude > 0.0001f ? d.normalized : (destino - pos).normalized;
	}

	static Vector2 Rotar(Vector2 v, float grados) {
		float a = grados * Mathf.Deg2Rad;
		return new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));
	}

	void Disparar(Vector2 dir, float rapidez, Sprite s, Color c, float r) {
		Proyectil.Crear(pos + dir * 0.4f, dir * rapidez * (1f + (dificultad - 1f) * 0.1f), dano, r, s, false, c, 5f);
		Sonido.Efecto(Sonido.I?.sDisparoEnemigo, 0.3f, 0.15f);
	}

	void Teletransportar(Mapa m, Vector2 jugador) {
		for (int intento = 0; intento < 20; intento++) {
			var p = jugador + Random.insideUnitCircle.normalized * Random.Range(4f, 7f);
			var k = Mapa.CeldaDe(p);
			if (!m.Transitable(k.x, k.y) || (sala != null && !sala.datos.Contiene(k, 2))) continue;
			Efectos.Particulas(pos, new Color(1f, 0.4f, 0.4f), 6, 2f);
			pos = Mapa.CentroDe(k);
			invisibilidad = 0.45f;
			return;
		}
	}

	void MostrarLinea(Vector2 a, Vector2 b, Color c) {
		if (lineaAviso == null) lineaAviso = Lineas.Crear(transform, new[] { a, b }, c, 0.5f);
		lineaAviso.gameObject.SetActive(true);
		lineaAviso.SetPosition(0, Iso.V3(a, 0.04f));
		lineaAviso.SetPosition(1, Iso.V3(b, 0.04f));
		lineaAviso.startColor = lineaAviso.endColor = c;
	}

	void OcultarLinea() {
		if (lineaAviso != null) lineaAviso.gameObject.SetActive(false);
	}

	public void Golpear(float d, Vector2 dir, bool critico) {
		if (muerto) return;
		vida -= d;
		empuje = dir * (tipo == TipoEnemigo.Impresora ? 2.5f : 5f);
		cuerpo.Destellar();
		Efectos.Numero(pos, d, critico ? new Color(1f, 0.85f, 0.2f) : Color.white, critico);
		Sonido.Efecto(Sonido.I?.sGolpe, 0.45f, 0.12f);
		if (vida <= 0f) Morir();
	}

	public void Morir() {
		if (muerto) return;
		muerto = true;
		Vivos--;
		OcultarLinea();
		Objetivos.Lista.Remove(this);
		Partida.enemigosEliminados++;
		int monedas = Mathf.RoundToInt(def.monedas * (1f + 0.15f * (Partida.nivel - 1)));
		Efectos.Monedas(pos, monedas);
		if (Random.value < 0.06f) Recogible.Crear(Recogible.Tipo.Cafe, pos, 0);
		Efectos.Particulas(pos, tipo == TipoEnemigo.Virus ? new Color(0.5f, 1f, 0.3f) : tipo == TipoEnemigo.Bicho ? new Color(1f, 0.3f, 0.25f) : new Color(0.8f, 0.8f, 0.9f), 12, 4f);
		Sonido.Efecto(Sonido.I?.sMuerteEnemigo, 0.55f, 0.15f);
		sala?.EnemigoMuerto(this);
		Destroy(gameObject);
	}
}
