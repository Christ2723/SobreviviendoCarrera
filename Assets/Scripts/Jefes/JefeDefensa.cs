using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//Quinto nivel: la Defensa Final en el auditorio. Los cuatro profesores forman el jurado y el Profesor del Proyecto
//Integrador preside. Una sola barra de progreso dividida en cuatro fases: en cada una baja un profesor
//(en el orden en que el jugador los enfrentó) y usa una versión breve de su habilidad. En la última fase
//se combinan dos patrones ya aprendidos, con el cronograma marcando siempre franjas seguras.
public class JefeDefensa : Jefe {

	public readonly Profesor[] miembros = new Profesor[4];
	public Profesor presidente;
	public int fase = -1;
	readonly Vector2[] asientos = new Vector2[4];
	float vidaPorFase;

	public override int Segmentos => 4;
	protected override float LimiteVida => fase >= 0 && fase < 4 ? vidaPorFase * (3 - fase) : 0f;
	public override bool Golpeable => base.Golpeable && fase >= 0;

	public static int IndiceProfesor(ZonaId z) => (int)z;   //Programación→Fausto, Biblioteca→Iván, Redes→Gioberty, Cómputos→Santana

	protected override void Configurar() {
		nombre = "Defensa Final";
		subtitulo = "Proyecto Integrador · Jurado: Fausto, Iván, Gioberty y Santana";
		frase = "Se abre la defensa del proyecto integrador.";
		vidaPorFase = 330f * Partida.FactorNivel(5) * Partida.FactorTiempo;
		vidaMax = vidaPorFase * 4f;

		//Mesa del jurado: los cuatro profesores sentados detrás y el presidente en el centro
		var mesa = geo.mesaJurado.OrderBy(p => p.x).ToList();
		if (mesa.Count < 5) {
			mesa = new List<Vector2>();
			for (int i = 0; i < 13; i++) mesa.Add(new Vector2(arena.xMin + 4.5f + i, arena.yMax - 3.5f));
		}
		int[] sillas = { 1, 4, 8, 11 };
		for (int i = 0; i < 4; i++) {
			var m = mesa[Mathf.Min(mesa.Count - 1, sillas[i] * mesa.Count / 13)];
			asientos[i] = m + new Vector2(0f, 0.9f);
			miembros[i] = Profesor.Crear(i, asientos[i]);
			miembros[i].Fijar(miembros[i].spr.sentado);
			miembros[i].mirandoIzquierda = i >= 2;
		}
		var centroMesa = mesa[mesa.Count / 2];
		presidente = Profesor.Crear(4, centroMesa + new Vector2(0f, 1.2f));
		presidente.Fijar(presidente.spr.reposo[0]);
		actor = null;
	}

	protected override IEnumerator Intro() {
		Sonido.Efecto(Sonido.I?.sCampana, 0.9f, 0f);
		HUD.I?.Anunciar("DEFENSA FINAL", "Proyecto Integrador", "Jurado: Fausto · Iván · Gioberty · Santana", 3f);
		presidente.Decir(frase, 3f);
		yield return Esperar(2.6f);
	}

	protected override IEnumerator Ciclo() {
		var orden = new int[4];
		for (int i = 0; i < 4; i++) orden[i] = IndiceProfesor(Partida.orden[i]);
		for (fase = 0; fase < 4 && !Muerto; fase++) {
			var prof = miembros[orden[fase]];
			string n = Zonas.Todas[orden[fase]].jefe;
			presidente.Decir("Fase " + (fase + 1) + ": turno de " + n, 2.2f, DORADO);
			Sonido.Efecto(Sonido.I?.sCampana, 0.7f, 0f);
			HUD.I?.Mensaje("Fase " + (fase + 1) + " de 4 · " + n + (fase == 3 ? " (patrones combinados)" : ""), DORADO);
			prof.Soltar();
			yield return prof.Caminar(EnArena(arena.center + new Vector2(0f, 1.5f)), 3.5f);
			actor = prof;
			float limite = LimiteVida;
			var rutina = StartCoroutine(fase < 3 ? Breve(prof, orden[fase]) : Combinada(prof, orden));
			while (vida > limite + 0.01f && !Muerto) yield return null;
			StopCoroutine(rutina);
			LimpiarAtaques();
			actor = null;
			prof.Pose(prof.spr.dano, 0.8f);
			prof.Decir("¡Aprobado!", 2f, VERDE);
			Efectos.Particulas(prof.pos, DORADO, 16, 4f, 1f);
			yield return Esperar(0.8f);
			yield return prof.Caminar(asientos[orden[fase]], 4f);
			prof.Fijar(prof.spr.sentado);
			iteraciones++;
		}
		if (!Muerto) Morir();
	}

	//Versión breve de la habilidad característica de cada profesor, en bucle hasta completar su fase
	IEnumerator Breve(Profesor p, int indice) {
		Registro.Add("Breve " + indice);
		while (true) {
			switch (indice) {
				case 0:
					yield return VentanasCodigo(p, false, 0);
					yield return Llaves(p, 2, Random.value < 0.5f);
					break;
				case 1:
					yield return PilaLibros(p, 4);
					yield return ArbolNodos(p, 2);
					break;
				case 2:
					yield return RutaPaquete(p, 5);
					yield return Antena(p, 2);
					break;
				default:
					yield return Cronograma(p, 3);
					yield return ListaTareas(p, 3);
					break;
			}
			p.Decir("Pregunta del jurado…", 1.4f);
			yield return Esperar(1.4f);
			yield return Reposicionar(p);
		}
	}

	//Última fase: dos patrones a la vez. Santana (desde la mesa o en la arena) proyecta el cronograma con franjas
	//seguras marcadas y el otro profesor ataca con su patrón de proyectiles.
	IEnumerator Combinada(Profesor p, int[] orden) {
		Registro.Add("Combinada");
		int cuarto = orden[3];
		int santana = 3;
		while (true) {
			var seguras = new List<Rect>();
			if (cuarto == santana) {
				var compañero = miembros[orden[2]];
				var r = StartCoroutine(Cronograma(p, 2, seguras));
				yield return null;
				yield return Proyectiles(compañero, orden[2]);
				yield return r;
				yield return ListaTareas(p, 3);
			} else {
				var r = StartCoroutine(Cronograma(miembros[santana], 2, seguras));
				yield return null;
				yield return Proyectiles(p, cuarto);
				yield return r;
			}
			p.Decir("Última pregunta…", 1.3f);
			yield return Esperar(1.3f);
			yield return Reposicionar(p);
		}
	}

	//Patrón de proyectiles de cada profesor (sin ataques de suelo, para no tapar las franjas seguras)
	IEnumerator Proyectiles(Profesor p, int indice) {
		switch (indice) {
			case 0: yield return VentanasCodigo(p, false, 0); break;
			case 1: yield return VentanasVioletas(p, 4); break;
			case 2: yield return Antena(p, 2); break;
			default: yield return ListaTareas(p, 3); break;
		}
	}

	protected override void Morir() {
		if (Muerto) return;
		base.Morir();
		foreach (var m in miembros) {
			if (m == null) continue;
			m.Soltar();
			m.Pose(m.spr.celebra, 5f, true);
		}
		presidente.Decir("¡Felicidades, ingeniero!", 4f, DORADO);
	}
}
