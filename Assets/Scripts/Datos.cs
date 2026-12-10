using UnityEngine;

//Definiciones fijas del juego: protagonistas, zonas de la universidad, enemigos y mejoras permanentes.

public class DefPersonaje {
	public string nombre;
	public string especialidad;
	public string descripcion;
	public Color color;
	public float vida;
	public float dano;
	public float defensa;      //fracción del daño que se evita (0..1)
	public float velocidad;    //unidades por segundo
	public float cadencia;     //segundos entre disparos
	public float enfriamientoEsquiva;
	public float alcance;      //unidades que recorre su proyectil
}

public static class Personajes {
	public const int STANLEY = 0, CHRISTOPHER = 1, RAIDIMIL = 2;

	public static readonly DefPersonaje[] Todos = {
		new DefPersonaje {
			nombre = "Stanley", especialidad = "Defensa",
			descripcion = "Aguanta trasnochadas y parciales seguidos. Más vida y defensa.",
			color = new Color(0.25f, 0.55f, 0.95f),
			vida = 125f, dano = 10f, defensa = 0.18f, velocidad = 5.3f, cadencia = 0.24f, enfriamientoEsquiva = 0.65f, alcance = 7.5f
		},
		new DefPersonaje {
			nombre = "Christopher", especialidad = "Velocidad",
			descripcion = "Llega a tiempo a todas las clases. Corre, esquiva y dispara más rápido.",
			color = new Color(0.98f, 0.8f, 0.15f),
			vida = 95f, dano = 9f, defensa = 0.05f, velocidad = 6.6f, cadencia = 0.18f, enfriamientoEsquiva = 0.4f, alcance = 7f
		},
		new DefPersonaje {
			nombre = "Raidimil", especialidad = "Daño",
			descripcion = "Compila a la primera. Cada línea de código pega más fuerte.",
			color = new Color(0.92f, 0.28f, 0.22f),
			vida = 95f, dano = 14.5f, defensa = 0.05f, velocidad = 5.5f, cadencia = 0.26f, enfriamientoEsquiva = 0.6f, alcance = 8f
		},
	};
}

public enum ZonaId { Programacion = 0, Biblioteca = 1, Redes = 2, Computos = 3, Auditorio = 4 }

public enum TipoEnemigo { Bicho = 0, Virus = 1, Monitor = 2, Impresora = 3, Ventana = 4 }

public class DefZona {
	public ZonaId id;
	public string nombre;
	public string jefe;
	public string materia;
	public Color fondo;
	public Color luz;
	public TipoEnemigo[] enemigos;
	public string musica;
}

public static class Zonas {
	public static readonly DefZona[] Todas = {
		new DefZona { id = ZonaId.Programacion, nombre = "Laboratorio de Programación", jefe = "Fausto", materia = "Programación",
			fondo = new Color(0.09f, 0.07f, 0.14f), luz = new Color(1f, 0.97f, 1f),
			enemigos = new[] { TipoEnemigo.Bicho, TipoEnemigo.Ventana, TipoEnemigo.Monitor } },
		new DefZona { id = ZonaId.Biblioteca, nombre = "Biblioteca", jefe = "Iván", materia = "Estructuras de Datos",
			fondo = new Color(0.12f, 0.08f, 0.05f), luz = new Color(1f, 0.95f, 0.86f),
			enemigos = new[] { TipoEnemigo.Bicho, TipoEnemigo.Impresora, TipoEnemigo.Virus } },
		new DefZona { id = ZonaId.Redes, nombre = "Laboratorio de Redes", jefe = "Gioberty", materia = "Redes",
			fondo = new Color(0.04f, 0.08f, 0.14f), luz = new Color(0.92f, 0.97f, 1f),
			enemigos = new[] { TipoEnemigo.Virus, TipoEnemigo.Monitor, TipoEnemigo.Ventana } },
		new DefZona { id = ZonaId.Computos, nombre = "Centro de Cómputos", jefe = "Santana", materia = "Ingeniería de Software",
			fondo = new Color(0.04f, 0.11f, 0.08f), luz = new Color(0.94f, 1f, 0.95f),
			enemigos = new[] { TipoEnemigo.Monitor, TipoEnemigo.Impresora, TipoEnemigo.Bicho, TipoEnemigo.Virus } },
		new DefZona { id = ZonaId.Auditorio, nombre = "Auditorio de Graduación", jefe = "Defensa Final", materia = "Proyecto Integrador",
			fondo = new Color(0.1f, 0.04f, 0.06f), luz = new Color(1f, 0.94f, 0.9f),
			enemigos = new[] { TipoEnemigo.Bicho, TipoEnemigo.Virus, TipoEnemigo.Monitor, TipoEnemigo.Impresora, TipoEnemigo.Ventana } },
	};

	public static DefZona De(ZonaId id) => Todas[(int)id];
}

public class DefEnemigo {
	public string nombre;
	public float vida;
	public float dano;
	public float velocidad;
	public float radio;
	public int monedas;
	public bool distancia;
}

public static class Enemigos {
	public static readonly DefEnemigo[] Todos = {
		new DefEnemigo { nombre = "Bug", vida = 22f, dano = 9f, velocidad = 3.1f, radio = 0.35f, monedas = 2 },
		new DefEnemigo { nombre = "Virus", vida = 30f, dano = 12f, velocidad = 2.4f, radio = 0.4f, monedas = 3 },
		new DefEnemigo { nombre = "Monitor dañado", vida = 34f, dano = 9f, velocidad = 1.9f, radio = 0.42f, monedas = 3, distancia = true },
		new DefEnemigo { nombre = "Impresora atascada", vida = 44f, dano = 8f, velocidad = 1.4f, radio = 0.48f, monedas = 4, distancia = true },
		new DefEnemigo { nombre = "Ventana de error", vida = 28f, dano = 8f, velocidad = 2.2f, radio = 0.4f, monedas = 3, distancia = true },
	};
}

//Mejoras permanentes compartidas por los tres personajes
public static class Mejoras {
	public const int SALUD = 0, DANO = 1, DEFENSA = 2, VELOCIDAD = 3;
	public const int NIVEL_MAX = 10;

	public static readonly string[] Nombres = { "Salud máxima", "Daño", "Defensa", "Velocidad" };
	public static readonly string[] Detalle = {
		"+12 % vida máxima por nivel",
		"+10 % daño por nivel",
		"-4 % daño recibido por nivel",
		"+4 % velocidad por nivel",
	};

	public static int Precio(int nivelActual) => 25 + 20 * nivelActual + 5 * nivelActual * nivelActual;

	public static float FactorSalud(int n) => 1f + 0.12f * n;
	public static float FactorDano(int n) => 1f + 0.10f * n;
	public static float DefensaExtra(int n) => 0.04f * n;
	public static float FactorVelocidad(int n) => 1f + 0.04f * n;
}

//Estadísticas finales de un personaje con las mejoras aplicadas
public struct Estadisticas {
	public float vidaMax, dano, defensa, velocidad, cadencia, enfriamientoEsquiva, alcance;

	public static Estadisticas Calcular(int personaje, int[] mejoras) {
		var p = Personajes.Todos[personaje];
		return new Estadisticas {
			vidaMax = Mathf.Round(p.vida * Mejoras.FactorSalud(mejoras[Mejoras.SALUD])),
			dano = p.dano * Mejoras.FactorDano(mejoras[Mejoras.DANO]),
			defensa = Mathf.Min(0.65f, p.defensa + Mejoras.DefensaExtra(mejoras[Mejoras.DEFENSA])),
			velocidad = p.velocidad * Mejoras.FactorVelocidad(mejoras[Mejoras.VELOCIDAD]),
			cadencia = p.cadencia,
			enfriamientoEsquiva = p.enfriamientoEsquiva,
			alcance = p.alcance,
		};
	}

	//Texto "antes → después" de una mejora para un personaje
	public static string Vista(int personaje, int mejora, int[] niveles) {
		var antes = Calcular(personaje, niveles);
		var copia = (int[])niveles.Clone();
		copia[mejora] = Mathf.Min(Mejoras.NIVEL_MAX, copia[mejora] + 1);
		var despues = Calcular(personaje, copia);
		switch (mejora) {
			case Mejoras.SALUD: return antes.vidaMax.ToString("0") + " → " + despues.vidaMax.ToString("0") + " PV";
			case Mejoras.DANO: return antes.dano.ToString("0.0") + " → " + despues.dano.ToString("0.0") + " daño";
			case Mejoras.DEFENSA: return Mathf.RoundToInt(antes.defensa * 100f) + " % → " + Mathf.RoundToInt(despues.defensa * 100f) + " %";
			default: return antes.velocidad.ToString("0.0") + " → " + despues.velocidad.ToString("0.0") + " m/s";
		}
	}
}
