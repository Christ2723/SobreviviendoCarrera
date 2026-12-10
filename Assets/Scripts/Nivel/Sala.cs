using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//Lógica de una sala durante la partida: al entrar a una sala de combate se cierran las puertas y aparecen
//oleadas de enemigos; al vencerlas se abren. La sala del jefe despierta al profesor.
public class Sala {

	public readonly SalaDatos datos;
	public bool visitada, completada, activa;
	public int oleadas, oleadaActual, pendientes;
	readonly Nivel nivel;

	public Sala(SalaDatos d, Nivel n) {
		datos = d;
		nivel = n;
		completada = d.tipo == TipoSala.Entrada || d.tipo == TipoSala.Descanso;
	}

	public void Entrar() {
		bool primera = !visitada;
		visitada = true;
		if (completada || activa) return;
		if (datos.tipo == TipoSala.Combate) {
			activa = true;
			nivel.CerrarPuertas(datos, true);
			int n = Partida.nivel;
			oleadas = n >= 3 ? 2 : 1;
			if (Partida.tiempo > 600f) oleadas++;
			oleadaActual = 0;
			nivel.StartCoroutine(Oleada());
		} else if (datos.tipo == TipoSala.Jefe && primera) {
			activa = true;
			nivel.CerrarPuertas(datos, true);
			nivel.IniciarJefe(this);
		}
	}

	IEnumerator Oleada() {
		oleadaActual++;
		pendientes++; //reserva: la oleada cuenta como pendiente hasta terminar de aparecer
		yield return new WaitForSeconds(oleadaActual == 1 ? 0.5f : 0.8f);
		int n = Partida.nivel;
		int cantidad = Mathf.Min(9, 3 + n + Mathf.FloorToInt(Partida.tiempo / 300f) + (oleadaActual > 1 ? -1 : 0));
		var zona = Partida.DefZona;
		var jugador = Jugador.I;
		var usados = new HashSet<Vector2Int>();
		var candidatos = new List<Vector2Int>(datos.apariciones);
		//también celdas libres al azar para variar
		var m = Mundo.Mapa;
		for (int i = 0; i < 30; i++) {
			var c = new Vector2Int(Random.Range(datos.rect.xMin + 2, datos.rect.xMax - 2), Random.Range(datos.rect.yMin + 2, datos.rect.yMax - 2));
			if (m.Transitable(c.x, c.y)) candidatos.Add(c);
		}
		for (int i = 0; i < cantidad; i++) {
			Vector2Int celda = datos.Centro;
			for (int intento = 0; intento < 20; intento++) {
				var c = candidatos[Random.Range(0, candidatos.Count)];
				if (usados.Contains(c) || !m.Transitable(c.x, c.y)) continue;
				if (jugador != null && Vector2.Distance(Mapa.CentroDe(c), jugador.pos) < 3.5f) continue;
				celda = c;
				break;
			}
			usados.Add(celda);
			//en el primer nivel abundan los bugs (más fáciles)
			TipoEnemigo tipo = zona.enemigos[Random.Range(0, zona.enemigos.Length)];
			if (n == 1 && Random.value < 0.35f) tipo = TipoEnemigo.Bicho;
			pendientes++;
			nivel.StartCoroutine(Aparecer(tipo, Mapa.CentroDe(celda)));
			yield return new WaitForSeconds(0.12f);
		}
		pendientes--;
	}

	IEnumerator Aparecer(TipoEnemigo tipo, Vector2 p) {
		Peligro.Circulo(p, 0.55f, 0.7f, 0.05f, 0f, new Color(0.75f, 0.35f, 1f));
		yield return new WaitForSeconds(0.75f);
		pendientes--;
		if (!activa || nivel.Terminando) yield break;
		Enemigo.Crear(tipo, p, Partida.Dificultad, this);
		Efectos.Particulas(p, new Color(0.75f, 0.35f, 1f), 8, 3f);
	}

	public void EnemigoMuerto(Enemigo e) { }

	public void Actualizar() {
		if (!activa || datos.tipo != TipoSala.Combate) return;
		if (pendientes > 0) return;
		if (ContarVivos() > 0) return;
		if (oleadaActual < oleadas) {
			nivel.StartCoroutine(Oleada());
			return;
		}
		Completar();
	}

	int ContarVivos() {
		int n = 0;
		foreach (var o in Objetivos.Lista) if (o is Enemigo e && e.sala == this) n++;
		return n;
	}

	public void Completar() {
		if (completada) return;
		completada = true;
		activa = false;
		nivel.CerrarPuertas(datos, false);
		nivel.SalaCompletada(this);
	}
}
