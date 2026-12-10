using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

//Sala de mejoras: elegir protagonista y gastar monedas en mejoras permanentes antes de cada intento
public class SalaMejoras : MonoBehaviour {

	[System.Serializable]
	public class Tarjeta {
		public Button boton;
		public Image fondo, retrato;
		public TextoPixel nombre, especialidad, datos;
	}

	[System.Serializable]
	public class Fila {
		public TextoPixel nombre, nivel, efecto, precio;
		public Button comprar;
		public Image icono;
	}

	public Tarjeta[] tarjetas;
	public Fila[] filas;
	public TextoPixel monedas, descripcion, estadisticas;
	public Button comenzar, menu;
	public int seleccionado;
	Figura figura;

	void Start() {
		Time.timeScale = 1f;
		Cursor.visible = true;
		Partida.Activa = false;
		Sonido.Musica(Sonido.I?.mMejoras);
		seleccionado = Progreso.D.ultimoPersonaje;
		for (int i = 0; i < tarjetas.Length; i++) {
			int k = i;
			tarjetas[i].boton.onClick.AddListener(() => Seleccionar(k));
		}
		for (int i = 0; i < filas.Length; i++) {
			int k = i;
			filas[i].comprar.onClick.AddListener(() => Comprar(k));
		}
		comenzar.onClick.AddListener(Comenzar);
		menu.onClick.AddListener(() => { Sonido.Efecto(Sonido.I?.sBoton, 0.7f, 0f); Escenas.Cargar(Escenas.MENU); });
		var dio = Diorama.I;
		if (dio != null) figura = Figura.Crear(Biblioteca.I.personajes[seleccionado].quietoFrente, dio.sala.CentroMundo - Iso.Arriba * 0.5f);
		Refrescar();
	}

	public void Seleccionar(int i) {
		seleccionado = Mathf.Clamp(i, 0, 2);
		Progreso.D.ultimoPersonaje = seleccionado;
		Sonido.Efecto(Sonido.I?.sBoton, 0.7f, 0f);
		if (figura != null) figura.Cambiar(Biblioteca.I.personajes[seleccionado].quietoFrente);
		Refrescar();
	}

	public bool Comprar(int mejora) {
		bool ok = Progreso.Comprar(mejora);
		Sonido.Efecto(ok ? Sonido.I?.sCompra : Sonido.I?.sError, 0.8f, 0f);
		Refrescar();
		return ok;
	}

	public void Comenzar() {
		Sonido.Efecto(Sonido.I?.sBoton, 0.7f, 0f);
		Progreso.Guardar();
		Partida.Nueva(seleccionado);
		Escenas.Cargar(Escenas.PARTIDA);
	}

	public void Refrescar() {
		var d = Progreso.D;
		var b = Biblioteca.I;
		monedas.text = d.monedas.ToString();
		for (int i = 0; i < tarjetas.Length; i++) {
			var p = Personajes.Todos[i];
			var t = tarjetas[i];
			var e = Estadisticas.Calcular(i, d.mejoras);
			bool sel = i == seleccionado;
			t.fondo.color = sel ? new Color(p.color.r * 0.55f, p.color.g * 0.55f, p.color.b * 0.55f, 0.95f) : new Color(0.08f, 0.09f, 0.14f, 0.9f);
			t.retrato.sprite = b.personajes[i].retrato;
			t.nombre.text = p.nombre.ToUpper();
			t.nombre.color = sel ? Color.white : Color.Lerp(p.color, Color.white, 0.35f);
			t.especialidad.text = p.especialidad;
			t.datos.text = "Vida " + e.vidaMax.ToString("0") + "   Daño " + e.dano.ToString("0.0") + "\nDefensa " + Mathf.RoundToInt(e.defensa * 100f) + "%   Vel. " + e.velocidad.ToString("0.0");
		}
		descripcion.text = "<#ffd34d>" + Personajes.Todos[seleccionado].nombre + "</>: " + Personajes.Todos[seleccionado].descripcion;
		for (int i = 0; i < filas.Length; i++) {
			var f = filas[i];
			int nv = d.mejoras[i];
			f.nombre.text = Mejoras.Nombres[i];
			f.nivel.text = "Nivel " + nv + "/" + Mejoras.NIVEL_MAX + "  " + new string('■', nv) + new string('□', Mejoras.NIVEL_MAX - nv);
			bool max = nv >= Mejoras.NIVEL_MAX;
			f.efecto.text = Mejoras.Detalle[i] + (max ? "" : "\n" + Personajes.Todos[seleccionado].nombre + ": " + Estadisticas.Vista(seleccionado, i, d.mejoras));
			f.precio.text = max ? "MÁXIMO" : Mejoras.Precio(nv) + " monedas";
			f.precio.color = max ? new Color(0.6f, 1f, 0.6f) : d.monedas >= Mejoras.Precio(nv) ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.45f, 0.4f);
			f.comprar.interactable = Progreso.PuedeComprar(i);
		}
		estadisticas.text = "Intentos: " + d.partidas + "   Graduaciones: " + d.graduaciones + "   Monedas ganadas en total: " + d.monedasTotales;
	}
}
