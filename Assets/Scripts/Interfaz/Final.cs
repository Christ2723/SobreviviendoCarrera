using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

//Pantalla final: graduación (victoria) o resumen de la derrota
public class Final : MonoBehaviour {

	public GameObject panelResumen;
	public TextoPixel titulo, subtitulo, resumen, grande;
	public Button otraVez, menu;
	public Diorama graduacion, derrota;
	public bool listo;

	void Start() {
		Time.timeScale = 1f;
		Cursor.visible = true;
		otraVez.onClick.AddListener(() => { Sonido.Efecto(Sonido.I?.sBoton, 0.7f, 0f); Escenas.Cargar(Escenas.MEJORAS); });
		menu.onClick.AddListener(() => { Sonido.Efecto(Sonido.I?.sBoton, 0.7f, 0f); Escenas.Cargar(Escenas.MENU); });
		panelResumen.SetActive(false);
		grande.text = "";
		bool gano = Partida.victoria;
		if (graduacion != null) graduacion.gameObject.SetActive(gano);
		if (derrota != null) derrota.gameObject.SetActive(!gano);
		var dio = gano ? graduacion : derrota;
		if (dio != null) {
			Diorama.I = dio;
			Mundo.Mapa = dio.mapa;
			CamaraIso.I?.Fondo(dio.fondo);
			CamaraIso.I?.Fijar(dio.sala.CentroMundo);
		}
		LlenarResumen();
		StartCoroutine(gano ? Graduacion(dio) : Derrota(dio));
	}

	void LlenarResumen() {
		var p = Personajes.Todos[Partida.personaje];
		var jefes = Partida.jefesDerrotados.Count == 0 ? "ninguno" : string.Join(", ", Partida.jefesDerrotados);
		titulo.text = Partida.victoria ? "¡GRADUADO!" : Partida.rendicion ? "INTENTO ABANDONADO" : "TE QUEMASTE";
		subtitulo.text = Partida.victoria ? "Ingeniería en Sistemas Computacionales" :
			"Llegaste al nivel " + Partida.nivel + ": " + Partida.DefZona.nombre;
		resumen.text =
			"Personaje: <#ffd34d>" + p.nombre + "</> (" + p.especialidad + ")\n" +
			"Jefes derrotados: <#ffd34d>" + Partida.jefesDerrotados.Count + " de 5</>\n  " + jefes + "\n" +
			"Monedas ganadas: <#ffd34d>" + Partida.monedasGanadas + "</>\n" +
			"Tiempo activo: " + HUD.Formato(Partida.tiempo) + "\n" +
			"Enemigos eliminados: " + Partida.enemigosEliminados + "\n" +
			"Monedas guardadas: " + Progreso.Monedas +
			(Partida.victoria ? "\n\nDiploma entregado por el Profesor del Proyecto Integrador ante el jurado de la Defensa Final." : "") +
			(Partida.victoria ? "" : "\n\nLas monedas se conservan. El próximo intento empieza en el nivel 1 con un mapa nuevo.");
	}

	IEnumerator Graduacion(Diorama dio) {
		Sonido.Musica(Sonido.I?.mGraduacion);
		var b = Biblioteca.I;
		var spr = b.personajes[Partida.personaje];
		var geo = dio.geo;
		var mesa = geo.mesaJurado.OrderBy(v => v.x).ToList();
		var frente = mesa.Count > 0 ? mesa[mesa.Count / 2] - new Vector2(0f, 1.6f) : dio.sala.CentroMundo;
		//jurado sentado y el presidente en el centro
		var jurado = new Profesor[4];
		int[] sillas = { 1, 4, 8, 11 };
		for (int i = 0; i < 4; i++) {
			var m = mesa.Count > 0 ? mesa[Mathf.Min(mesa.Count - 1, sillas[i] * mesa.Count / 13)] : frente;
			jurado[i] = Profesor.Crear(i, m + new Vector2(0f, 0.9f));
			jurado[i].Fijar(jurado[i].spr.sentado);
			jurado[i].mirandoIzquierda = i >= 2;
		}
		var presidente = Profesor.Crear(4, (mesa.Count > 0 ? mesa[mesa.Count / 2] : frente) + new Vector2(0f, 1.2f));
		var estudiante = Figura.Crear(spr.graduado.Take(1).ToArray(), dio.sala.CentroMundo - new Vector2(0f, 5f));
		var cam = CamaraIso.I;
		yield return new WaitForSeconds(0.5f);
		var caminata = new[] { spr.graduado[0], spr.caminarFrente[1], spr.graduado[0], spr.caminarFrente[3] };
		var rutina = StartCoroutine(estudiante.Caminar(caminata, frente, 2.2f));
		while ((estudiante.pos - frente).sqrMagnitude > 0.01f) {
			if (cam != null) cam.Fijar(Vector2.Lerp(dio.sala.CentroMundo, estudiante.pos, 0.6f));
			yield return null;
		}
		yield return rutina;
		//encuadre: la ceremonia queda a la izquierda, bajo el título y fuera del panel de resumen
		var encuadre = frente + Iso.Arriba * 1.4f + Iso.Derecha * 3.2f;
		var desde = cam != null ? cam.foco : encuadre;
		var caminaPresidente = StartCoroutine(presidente.Caminar(frente - Iso.Derecha * 1.4f + Iso.Arriba * 0.2f, 2f));
		for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) {
			if (cam != null) cam.Fijar(Vector2.Lerp(desde, encuadre, Mathf.SmoothStep(0f, 1f, t)));
			yield return null;
		}
		if (cam != null) cam.Fijar(encuadre);
		yield return caminaPresidente;
		estudiante.voltear = true;
		presidente.Mirar(estudiante.pos);
		presidente.Pose(presidente.spr.ataque1, 3f);
		presidente.Decir("¡Felicidades, " + Personajes.Todos[Partida.personaje].nombre + "!", 3f, Jefe.DORADO);
		Sonido.Efecto(Sonido.I?.sCampana, 0.9f, 0f);
		estudiante.Cambiar(new[] { spr.graduado[1] });
		yield return new WaitForSeconds(1.2f);
		grande.text = "¡Completaste la carrera!";
		Sonido.Efecto(Sonido.I?.sAplausos, 0.9f, 0f);
		foreach (var j in jurado) { j.Soltar(); j.Pose(j.spr.celebra, 30f, true); }
		estudiante.Cambiar(new[] { spr.graduado[2], spr.graduado[1] }, 2f);
		StartCoroutine(Confeti(frente));
		yield return new WaitForSeconds(2.2f);
		panelResumen.SetActive(true);
		listo = true;
	}

	IEnumerator Confeti(Vector2 centro) {
		var b = Biblioteca.I;
		Color[] colores = { new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.8f, 0.4f), new Color(1f, 1f, 1f), new Color(0.4f, 0.6f, 1f), new Color(1f, 0.4f, 0.4f) };
		float t = 0f;
		while (t < 12f) {
			t += Time.deltaTime;
			for (int i = 0; i < 3; i++) {
				var go = new GameObject("Confeti");
				go.transform.SetParent(Efectos.Contenedor, false);
				var p = centro + new Vector2(Random.Range(-6f, 6f), Random.Range(-4f, 4f));
				go.transform.position = Iso.V3(p, 5f);
				go.transform.rotation = Quaternion.Euler(Iso.INCLINACION, Iso.GIRO, Random.Range(0f, 360f));
				var sr = go.AddComponent<SpriteRenderer>();
				sr.sprite = b.confeti;
				sr.sharedMaterial = b.matTransparente;
				sr.color = colores[Random.Range(0, colores.Length)];
				var part = go.AddComponent<Particula>();
				part.vel = new Vector3(Random.Range(-0.5f, 0.5f), -1.5f, Random.Range(-0.5f, 0.5f));
				part.gravedad = 0.6f;
				part.vida = part.total = 4f;
				part.sr = sr;
			}
			yield return new WaitForSeconds(0.05f);
		}
	}

	IEnumerator Derrota(Diorama dio) {
		Sonido.Musica(Sonido.I?.mDerrota);
		var spr = Biblioteca.I.personajes[Partida.personaje];
		var f = Figura.Crear(new[] { Partida.rendicion ? spr.quietoEspalda[0] : spr.derrota }, dio.sala.CentroMundo);
		CamaraIso.I?.Fijar(dio.sala.CentroMundo + Iso.Derecha * 2.5f);
		yield return new WaitForSeconds(0.8f);
		panelResumen.SetActive(true);
		listo = true;
	}
}
