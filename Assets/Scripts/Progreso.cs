using System;
using System.IO;
using UnityEngine;

//Progreso permanente guardado en un archivo JSON local: monedas, mejoras y estadísticas.
//Se conserva al cerrar y volver a abrir el juego.
[Serializable]
public class DatosGuardados {
	public int monedas;
	public int[] mejoras = new int[4];
	public int partidas;
	public int graduaciones;
	public int mejorNivel;
	public int ultimoPersonaje;
	public int monedasTotales;
}

public static class Progreso {

	//Las pruebas automáticas usan otro archivo para no tocar la partida guardada del jugador
	public static string NombreArchivo = "progreso.json";

	static DatosGuardados datos;

	public static string Ruta => Path.Combine(Application.persistentDataPath, NombreArchivo);

	public static DatosGuardados D {
		get {
			if (datos == null) Cargar();
			return datos;
		}
	}

	public static void Cargar() {
		datos = null;
		try {
			if (File.Exists(Ruta)) datos = JsonUtility.FromJson<DatosGuardados>(File.ReadAllText(Ruta));
		} catch (Exception e) {
			Debug.LogWarning("No se pudo leer el progreso: " + e.Message);
		}
		if (datos == null) datos = new DatosGuardados();
		if (datos.mejoras == null || datos.mejoras.Length != 4) {
			var m = new int[4];
			if (datos.mejoras != null) for (int i = 0; i < Mathf.Min(4, datos.mejoras.Length); i++) m[i] = datos.mejoras[i];
			datos.mejoras = m;
		}
		for (int i = 0; i < 4; i++) datos.mejoras[i] = Mathf.Clamp(datos.mejoras[i], 0, Mejoras.NIVEL_MAX);
		datos.monedas = Mathf.Max(0, datos.monedas);
		datos.ultimoPersonaje = Mathf.Clamp(datos.ultimoPersonaje, 0, 2);
	}

	public static void Guardar() {
		try {
			Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
			File.WriteAllText(Ruta, JsonUtility.ToJson(D, true));
		} catch (Exception e) {
			Debug.LogWarning("No se pudo guardar el progreso: " + e.Message);
		}
	}

	//Olvida lo cargado (las pruebas lo usan para simular que el juego se cerró)
	public static void Descartar() => datos = null;

	public static void Borrar() {
		datos = new DatosGuardados();
		if (File.Exists(Ruta)) File.Delete(Ruta);
	}

	public static int Monedas => D.monedas;

	public static void SumarMonedas(int n) {
		D.monedas += n;
		D.monedasTotales += n;
	}

	public static int NivelMejora(int mejora) => D.mejoras[mejora];

	public static bool PuedeComprar(int mejora) =>
		D.mejoras[mejora] < Mejoras.NIVEL_MAX && D.monedas >= Mejoras.Precio(D.mejoras[mejora]);

	public static bool Comprar(int mejora) {
		if (!PuedeComprar(mejora)) return false;
		D.monedas -= Mejoras.Precio(D.mejoras[mejora]);
		D.mejoras[mejora]++;
		Guardar();
		return true;
	}
}
