using System.Collections;
using UnityEngine;

//Escenario de fondo para el menú, la sala de mejoras y la pantalla final (una sala suelta del recinto)
public class Diorama : MonoBehaviour {

	public enum Tipo { Campus, Cafeteria, Auditorio }

	public Tipo tipo;
	public int semilla = 7;
	public bool panear;
	public Color fondo = new Color(0.08f, 0.1f, 0.14f);
	public Mapa mapa;
	public ConstructorMapa.Resultado geo;
	public SalaDatos sala;
	float t;

	public static Diorama I;

	void Awake() {
		I = this;
		var z = tipo == Tipo.Auditorio ? ZonaId.Auditorio : ZonaId.Programacion;
		var ts = tipo == Tipo.Campus ? TipoSala.Entrada : tipo == Tipo.Cafeteria ? TipoSala.Descanso : TipoSala.Jefe;
		mapa = Generador.Suelta(semilla, z, ts);
		if (tipo == Tipo.Campus) mapa.letrero = "UTESA";
		Mundo.Mapa = mapa;
		sala = mapa.salas[0];
		geo = ConstructorMapa.Construir(mapa, semilla, transform);
	}

	void Start() {
		var cam = CamaraIso.I;
		if (cam != null) {
			cam.Fondo(fondo);
			cam.Fijar(sala.CentroMundo);
		}
	}

	void OnDestroy() {
		if (I == this) I = null;
	}

	void Update() {
		if (!panear) return;
		t += Time.deltaTime;
		var cam = CamaraIso.I;
		if (cam != null && cam.objetivo == null) cam.Fijar(sala.CentroMundo + Iso.Derecha * Mathf.Sin(t * 0.15f) * 2.5f + Iso.Arriba * Mathf.Sin(t * 0.11f) * 1f);
	}
}

//Personaje decorativo animado (estudiantes en los fondos)
public class Figura : MonoBehaviour {
	public Cuerpo cuerpo;
	public Vector2 pos;
	public Sprite[] cuadros;
	public float fps = 2.5f;
	public bool voltear;
	float t;

	public static Figura Crear(Sprite[] cuadros, Vector2 pos, Transform padre = null) {
		var go = new GameObject("Figura");
		if (padre != null) go.transform.SetParent(padre, false);
		var f = go.AddComponent<Figura>();
		f.cuadros = cuadros;
		f.pos = pos;
		f.cuerpo = Cuerpo.Crear(go.transform, cuadros[0], 0.9f);
		f.t = Random.value;
		go.transform.position = Iso.V3(pos);
		return f;
	}

	public void Cambiar(Sprite[] nuevos, float nuevosFps = 2.5f) {
		cuadros = nuevos;
		fps = nuevosFps;
	}

	public IEnumerator Caminar(Sprite[] caminata, Vector2 destino, float rapidez) {
		var antes = cuadros;
		var antesFps = fps;
		Cambiar(caminata, 9f);
		while ((destino - pos).sqrMagnitude > 0.01f) {
			var d = destino - pos;
			voltear = Iso.APantalla(d).x < 0f;
			pos += Vector2.ClampMagnitude(d, rapidez * Time.deltaTime);
			yield return null;
		}
		pos = destino;
		Cambiar(antes, antesFps);
	}

	void Update() {
		t += Time.deltaTime;
		if (cuadros != null && cuadros.Length > 0) cuerpo.Mostrar(Cuerpo.Cuadro(cuadros, t, fps), voltear);
		transform.position = Iso.V3(pos);
	}
}
