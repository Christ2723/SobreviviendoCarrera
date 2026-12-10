using System.Collections;
using UnityEngine;

//Parte visible de un profesor: sprite con sus poses (reposo, caminata, ataque principal, ataque secundario,
//especial, daño, derrota y sentado), globo de texto y movimiento por la arena.
public class Profesor : MonoBehaviour {

	public int indice;           //0 Fausto, 1 Iván, 2 Gioberty, 3 Santana, 4 Profesor del Proyecto Integrador
	public Vector2 pos;
	public float altura;
	public Cuerpo cuerpo;
	public SpritesJefe spr;
	public bool mirandoIzquierda;
	public bool fantasma;
	Sprite[] pose;
	float tiempoPose, animT, poseT;
	bool poseBucle;
	bool caminando;
	TextoMundo globo;
	float tiempoGlobo;

	public static Profesor Crear(int indice, Vector2 pos, Transform padre = null) {
		var go = new GameObject("Profesor " + indice);
		if (padre != null) go.transform.SetParent(padre, false);
		var p = go.AddComponent<Profesor>();
		p.indice = indice;
		p.pos = pos;
		p.spr = Biblioteca.I.jefes[indice];
		p.cuerpo = Cuerpo.Crear(go.transform, p.spr.reposo[0], 1.3f);
		go.transform.position = Iso.V3(pos);
		return p;
	}

	public void HacerFantasma(Color c) {
		fantasma = true;
		cuerpo.sr.sharedMaterial = Biblioteca.I.matTransparente;
		cuerpo.sr.color = c;
		if (cuerpo.sombra != null) cuerpo.sombra.enabled = false;
	}

	//Reproduce una animación: los cuadros de preparación una vez y luego repite el resto
	//(ataques ×4 y especial ×6 repiten desde el tercero; daño y derrota se quedan en el último)
	public void Pose(Sprite[] s, float duracion, bool bucle = false) {
		pose = s;
		tiempoPose = duracion;
		poseT = 0f;
		poseBucle = bucle;
	}

	public void Pose(Sprite s, float duracion) => Pose(new[] { s }, duracion);

	Sprite CuadroPose() {
		int n = pose.Length;
		int i = Mathf.FloorToInt(poseT * 9f);
		if (poseBucle) return pose[Mathf.FloorToInt(poseT * 4f) % n];
		if (i < n) return pose[i];
		if (n <= 3) return pose[n - 1];
		return pose[2 + (i - 2) % (n - 2)];
	}

	public void Decir(string texto, float duracion, Color? color = null) {
		if (globo == null) {
			globo = TextoMundo.Crear(transform, texto, color ?? Color.white);
			globo.fondo = true;
			globo.Ajustar(110);
		}
		globo.gameObject.SetActive(true);
		globo.Color = color ?? Color.white;
		globo.Texto = texto;
		globo.transform.localPosition = new Vector3(0f, 2.75f, 0f);
		tiempoGlobo = duracion;
	}

	public void Callar() {
		tiempoGlobo = 0f;
		if (globo != null) globo.gameObject.SetActive(false);
	}

	public void Mirar(Vector2 punto) {
		var s = Iso.APantalla(punto - pos);
		if (Mathf.Abs(s.x) > 0.05f) mirandoIzquierda = s.x < 0f;
	}

	public IEnumerator Caminar(Vector2 destino, float rapidez) {
		caminando = true;
		while ((destino - pos).sqrMagnitude > 0.01f) {
			var d = destino - pos;
			Mirar(destino);
			pos += Vector2.ClampMagnitude(d, rapidez * Time.deltaTime);
			yield return null;
		}
		pos = destino;
		caminando = false;
	}

	public void Detener() => caminando = false;

	void Update() {
		float dt = Time.deltaTime;
		animT += dt;
		if (tiempoPose > 0f) tiempoPose -= dt;
		poseT += dt;
		if (tiempoGlobo > 0f) {
			tiempoGlobo -= dt;
			if (tiempoGlobo <= 0f && globo != null) globo.gameObject.SetActive(false);
		}
		Sprite s;
		if (tiempoPose > 0f && pose != null && pose.Length > 0) s = CuadroPose();
		else if (caminando) s = Cuerpo.Cuadro(spr.caminata, animT, 7f);
		else s = Cuerpo.Cuadro(spr.reposo, animT, 3f);
		cuerpo.Mostrar(s, mirandoIzquierda);
		transform.position = Iso.V3(pos, altura);
	}

	//Pose fija que no se interrumpe (sentado en el jurado, derrotado)
	public void Fijar(Sprite s) {
		Pose(s, 99999f);
	}

	public void Fijar(Sprite[] s) {
		Pose(s, 99999f);
	}

	public void Soltar() => tiempoPose = 0f;
}
