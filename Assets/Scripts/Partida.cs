using System.Collections.Generic;
using UnityEngine;

//Estado del intento en curso: personaje, orden de las zonas, nivel, tiempo activo y resultado.
//Es estático para sobrevivir a los cambios de escena entre niveles.
public static class Partida {

	public const int NIVELES = 5;

	public static bool Activa;
	public static int personaje;
	public static int semilla;
	public static int nivel = 1;
	public static readonly ZonaId[] orden = new ZonaId[NIVELES];
	public static float tiempo;
	public static int monedasGanadas;
	public static int enemigosEliminados;
	public static readonly List<string> jefesDerrotados = new List<string>();
	public static float vida = -1f;      //vida que se arrastra de un nivel al siguiente (-1 = llena)
	public static bool terminada;
	public static bool victoria;
	public static bool rendicion;

	//Semilla del siguiente intento (las pruebas pueden fijarla)
	public static int? semillaForzada;

	public static void Nueva(int personajeElegido) {
		personaje = Mathf.Clamp(personajeElegido, 0, Personajes.Todos.Length - 1);
		semilla = semillaForzada ?? unchecked(System.Environment.TickCount * 7919 + Random.Range(0, 1000000));
		semillaForzada = null;
		nivel = 1;
		tiempo = 0f;
		monedasGanadas = 0;
		enemigosEliminados = 0;
		jefesDerrotados.Clear();
		vida = -1f;
		terminada = false;
		victoria = false;
		rendicion = false;
		Activa = true;
		Barajar();
		Progreso.D.partidas++;
		Progreso.D.ultimoPersonaje = personaje;
		Progreso.Guardar();
	}

	//Las cuatro primeras zonas cambian de orden en cada intento; el auditorio siempre es el quinto nivel
	static void Barajar() {
		var r = new System.Random(semilla);
		var zonas = new List<ZonaId> { ZonaId.Programacion, ZonaId.Biblioteca, ZonaId.Redes, ZonaId.Computos };
		for (int i = zonas.Count - 1; i > 0; i--) {
			int j = r.Next(i + 1);
			(zonas[i], zonas[j]) = (zonas[j], zonas[i]);
		}
		for (int i = 0; i < 4; i++) orden[i] = zonas[i];
		orden[4] = ZonaId.Auditorio;
	}

	public static ZonaId Zona => orden[Mathf.Clamp(nivel - 1, 0, NIVELES - 1)];
	public static DefZona DefZona => Zonas.De(Zona);
	public static int SemillaNivel => unchecked(semilla * 31 + nivel * 7717);

	// ------------------------------------------------ Dificultad

	//Crece con el nivel (30 % por nivel) y con el tiempo activo de juego (4 % por minuto, hasta +60 %)
	public static float FactorNivel(int n) => 1f + 0.3f * (n - 1);
	public static float FactorTiempo => 1f + Mathf.Min(0.6f, tiempo / 60f * 0.04f);
	public static float Dificultad => FactorNivel(nivel) * FactorTiempo;

	public static void Terminar(bool gano) {
		if (terminada) return;
		terminada = true;
		victoria = gano;
		if (gano) Progreso.D.graduaciones++;
		Progreso.D.mejorNivel = Mathf.Max(Progreso.D.mejorNivel, gano ? NIVELES + 1 : nivel);
		Progreso.Guardar();
	}

	public static void GanarMonedas(int n) {
		monedasGanadas += n;
		Progreso.SumarMonedas(n);
	}
}
